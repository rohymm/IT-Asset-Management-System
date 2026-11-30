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

    public class AssignmentService
    {
        private readonly AssetManagementDbContext _dbContext;

        public AssignmentService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(AssignOutcome Outcome, AssignmentDto? Assignment)> AssignAsync(
            int assetId,
            AssignAssetDto dto,
            CancellationToken cancellationToken)
        {
            var asset = await _dbContext.Assets
                .FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);
            if (asset == null)
            {
                return (AssignOutcome.AssetNotFound, null);
            }

            var employee = await _dbContext.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == dto.EmployeeId, cancellationToken);
            if (employee == null)
            {
                return (AssignOutcome.EmployeeNotFound, null);
            }

            if (!employee.IsActive)
            {
                return (AssignOutcome.EmployeeInactive, null);
            }

            // Only an Available asset can be assigned
            if (asset.Status != AssetStatus.Available)
            {
                return (AssignOutcome.AssetNotAvailable, null);
            }

            // Both changes are saved together or not at all
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var assignment = new Assignment
            {
                AssetId = asset.Id,
                EmployeeId = employee.Id,
                AssignedAt = DateTimeOffset.UtcNow,
                Notes = dto.Notes?.Trim()
            };

            asset.Status = AssetStatus.Assigned;

            _dbContext.Assignments.Add(assignment);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (AssignOutcome.Assigned, new AssignmentDto
            {
                Id = assignment.Id,
                AssetId = assignment.AssetId,
                EmployeeId = assignment.EmployeeId,
                AssignedAt = assignment.AssignedAt,
                ReturnedAt = assignment.ReturnedAt,
                Notes = assignment.Notes
            });
        }
    }
}