using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Entities;
using ITAssetManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public enum AssignOutcome
    {
        Assigned,
        AssetNotFound,
        EmployeeNotFound,
        EmployeeInactive,
        AssetNotAvailable
    }

    public enum ReturnOutcome
    {
        Returned,
        AssetNotFound,
        NoOpenAssignment,
        InvalidCondition
    }

    public enum TransferOutcome
    {
        Transferred,
        AssetNotFound,
        NoOpenAssignment,
        EmployeeNotFound,
        EmployeeInactive,
        SameEmployee,
        AssetNotAssigned
    }

    public class AssignmentService
    {
        private readonly AssetManagementDbContext _dbContext;

        public AssignmentService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // ---------- Assign ----------
        public async Task<(AssignOutcome Outcome, AssignmentDto? Assignment)> AssignAsync(
            int assetId, AssignAssetDto dto, string changedBy, CancellationToken cancellationToken)
        {
            var asset = await _dbContext.Assets
                .FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);
            if (asset == null) return (AssignOutcome.AssetNotFound, null);

            var employee = await _dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == dto.EmployeeId, cancellationToken);
            if (employee == null) return (AssignOutcome.EmployeeNotFound, null);
            if (!employee.IsActive) return (AssignOutcome.EmployeeInactive, null);

            if (asset.Status != AssetStatus.Available) return (AssignOutcome.AssetNotAvailable, null);

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var assignment = new Assignment
            {
                AssetId = asset.Id,
                EmployeeId = employee.Id,
                AssignedAt = DateTimeOffset.UtcNow,
                Notes = dto.Notes?.Trim()
            };

            var old = asset.Status;
            asset.Status = AssetStatus.Assigned;

            _dbContext.Assignments.Add(assignment);
            _dbContext.AssetStatusHistory.Add(
                StatusHistoryWriter.Create(asset, old, AssetStatus.Assigned, "Assigned to employee", changedBy));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (AssignOutcome.Assigned, ToDto(assignment));
        }

        // ---------- Return ----------
        public async Task<ReturnOutcome> ReturnAsync(
            int assetId, ReturnAssetDto dto, string changedBy, CancellationToken cancellationToken)
        {
            // The client must send Available or Damaged
            if (dto.Condition != AssetStatus.Available && dto.Condition != AssetStatus.Damaged)
                return ReturnOutcome.InvalidCondition;

            var condition = dto.Condition!.Value;

            var asset = await _dbContext.Assets
                .FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);
            if (asset == null) return ReturnOutcome.AssetNotFound;

            var open = await _dbContext.Assignments
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.ReturnedAt == null, cancellationToken);
            if (open == null) return ReturnOutcome.NoOpenAssignment;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            open.ReturnedAt = DateTimeOffset.UtcNow;
            if (!string.IsNullOrWhiteSpace(dto.Notes))
            {
                open.Notes = string.IsNullOrWhiteSpace(open.Notes)
                    ? dto.Notes.Trim()
                    : $"{open.Notes} | Return: {dto.Notes.Trim()}";
            }

            var old = asset.Status;
            asset.Status = condition;

            _dbContext.AssetStatusHistory.Add(
                StatusHistoryWriter.Create(asset, old, condition, "Returned to IT", changedBy));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ReturnOutcome.Returned;
        }

        // ---------- Transfer ----------
        public async Task<(TransferOutcome Outcome, AssignmentDto? Assignment)> TransferAsync(
            int assetId, TransferAssetDto dto, string changedBy, CancellationToken cancellationToken)
        {
            var asset = await _dbContext.Assets
                .FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);
            if (asset == null) return (TransferOutcome.AssetNotFound, null);

            if (asset.Status != AssetStatus.Assigned) return (TransferOutcome.AssetNotAssigned, null);

            var open = await _dbContext.Assignments
                .FirstOrDefaultAsync(a => a.AssetId == assetId && a.ReturnedAt == null, cancellationToken);
            if (open == null) return (TransferOutcome.NoOpenAssignment, null);

            var target = await _dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == dto.ToEmployeeId, cancellationToken);
            if (target == null) return (TransferOutcome.EmployeeNotFound, null);
            if (!target.IsActive) return (TransferOutcome.EmployeeInactive, null);
            if (target.Id == open.EmployeeId) return (TransferOutcome.SameEmployee, null);

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var now = DateTimeOffset.UtcNow;
            open.ReturnedAt = now;

            // Save the close first so the "one open assignment" unique index allows the new row
            await _dbContext.SaveChangesAsync(cancellationToken);

            var next = new Assignment
            {
                AssetId = asset.Id,
                EmployeeId = target.Id,
                AssignedAt = now,
                Notes = dto.Notes?.Trim()
            };
            _dbContext.Assignments.Add(next);

            _dbContext.AssetStatusHistory.Add(
                StatusHistoryWriter.Create(
                    asset, AssetStatus.Assigned, AssetStatus.Assigned,
                    "Transferred between employees", changedBy));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (TransferOutcome.Transferred, ToDto(next));
        }

        private static AssignmentDto ToDto(Assignment a) => new()
        {
            Id = a.Id,
            AssetId = a.AssetId,
            EmployeeId = a.EmployeeId,
            AssignedAt = a.AssignedAt,
            ReturnedAt = a.ReturnedAt,
            Notes = a.Notes
        };
    }
}