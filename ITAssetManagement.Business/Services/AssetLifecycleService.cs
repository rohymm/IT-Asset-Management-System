using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public enum ChangeStatusOutcome
    {
        Changed,
        NotFound,
        InvalidTransition
    }

    public enum RetireOutcome
    {
        Retired,
        NotFound,
        InvalidStatus,
        HasOpenAssignment,
        HasOpenMaintenance
    }

    public class AssetLifecycleService
    {
        private readonly AssetManagementDbContext _dbContext;

        public AssetLifecycleService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // Allowed manual changes (from the lifecycle table in the analysis)
        private static bool IsAllowed(AssetStatus from, AssetStatus to) => (from, to) switch
        {
            (AssetStatus.Available, AssetStatus.Lost) => true,
            (AssetStatus.Assigned, AssetStatus.Lost) => true,
            (AssetStatus.Available, AssetStatus.Damaged) => true,
            // A lost device that is found and still has no open assignment
            (AssetStatus.Lost, AssetStatus.Available) => true,
            _ => false
        };

        public async Task<ChangeStatusOutcome> ChangeStatusAsync(
            int assetId, ChangeStatusDto dto, string changedBy, CancellationToken cancellationToken)
        {
            var asset = await _dbContext.Assets
                .FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);
            if (asset == null) return ChangeStatusOutcome.NotFound;

            if (!IsAllowed(asset.Status, dto.NewStatus)) return ChangeStatusOutcome.InvalidTransition;

            // A Lost asset can become Available only after its open assignment is closed (return)
            if (asset.Status == AssetStatus.Lost && dto.NewStatus == AssetStatus.Available)
            {
                bool stillAssigned = await _dbContext.Assignments
                    .AnyAsync(a => a.AssetId == assetId && a.ReturnedAt == null, cancellationToken);
                if (stillAssigned) return ChangeStatusOutcome.InvalidTransition;
            }

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var old = asset.Status;
            asset.Status = dto.NewStatus;
            _dbContext.AssetStatusHistory.Add(
                StatusHistoryWriter.Create(asset, old, dto.NewStatus, dto.Reason.Trim(), changedBy));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ChangeStatusOutcome.Changed;
        }

        public async Task<RetireOutcome> RetireAsync(
            int assetId, RetireAssetDto dto, string changedBy, CancellationToken cancellationToken)
        {
            var asset = await _dbContext.Assets
                .FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);
            if (asset == null) return RetireOutcome.NotFound;

            // Only Available, Damaged or Lost can be retired (never Assigned / UnderMaintenance / Retired)
            if (asset.Status != AssetStatus.Available &&
                asset.Status != AssetStatus.Damaged &&
                asset.Status != AssetStatus.Lost)
                return RetireOutcome.InvalidStatus;

            if (await _dbContext.Assignments.AnyAsync(a => a.AssetId == assetId && a.ReturnedAt == null, cancellationToken))
                return RetireOutcome.HasOpenAssignment;

            if (await _dbContext.MaintenanceRecords.AnyAsync(m => m.AssetId == assetId && m.CompletedAt == null, cancellationToken))
                return RetireOutcome.HasOpenMaintenance;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var old = asset.Status;
            asset.Status = AssetStatus.Retired;
            _dbContext.AssetStatusHistory.Add(
                StatusHistoryWriter.Create(asset, old, AssetStatus.Retired, dto.Reason.Trim(), changedBy));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return RetireOutcome.Retired;
        }
    }
}