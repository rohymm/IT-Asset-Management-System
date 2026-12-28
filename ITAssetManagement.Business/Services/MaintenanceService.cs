using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Entities;
using ITAssetManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public enum StartMaintenanceOutcome
    {
        Started,
        AssetNotFound,
        InvalidStatus,
        AlreadyInMaintenance
    }

    public enum CompleteMaintenanceOutcome
    {
        Completed,
        NotFound,
        AlreadyCompleted,
        InvalidResult
    }

    public class MaintenanceService
    {
        private readonly AssetManagementDbContext _dbContext;

        public MaintenanceService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(StartMaintenanceOutcome Outcome, int? RecordId)> StartAsync(
            int assetId, StartMaintenanceDto dto, string changedBy, CancellationToken cancellationToken)
        {
            var asset = await _dbContext.Assets
                .FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);
            if (asset == null) return (StartMaintenanceOutcome.AssetNotFound, null);

            if (asset.Status == AssetStatus.UnderMaintenance)
                return (StartMaintenanceOutcome.AlreadyInMaintenance, null);

            if (asset.Status != AssetStatus.Available && asset.Status != AssetStatus.Damaged)
                return (StartMaintenanceOutcome.InvalidStatus, null);

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var record = new MaintenanceRecord
            {
                AssetId = asset.Id,
                IssueDescription = dto.IssueDescription.Trim(),
                StartedAt = DateTimeOffset.UtcNow
            };

            var old = asset.Status;
            asset.Status = AssetStatus.UnderMaintenance;

            _dbContext.MaintenanceRecords.Add(record);
            _dbContext.AssetStatusHistory.Add(
                StatusHistoryWriter.Create(
                    asset, old, AssetStatus.UnderMaintenance, "Maintenance started", changedBy));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (StartMaintenanceOutcome.Started, record.Id);
        }

        public async Task<CompleteMaintenanceOutcome> CompleteAsync(
            int assetId, int recordId, CompleteMaintenanceDto dto,
            string changedBy, CancellationToken cancellationToken)
        {
            if (dto.ResultStatus != AssetStatus.Available && dto.ResultStatus != AssetStatus.Damaged)
                return CompleteMaintenanceOutcome.InvalidResult;

            var result = dto.ResultStatus!.Value;

            var record = await _dbContext.MaintenanceRecords
                .FirstOrDefaultAsync(m => m.Id == recordId && m.AssetId == assetId, cancellationToken);
            if (record == null) return CompleteMaintenanceOutcome.NotFound;
            if (record.CompletedAt != null) return CompleteMaintenanceOutcome.AlreadyCompleted;

            var asset = await _dbContext.Assets
                .FirstAsync(a => a.Id == assetId, cancellationToken);

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            record.CompletedAt = DateTimeOffset.UtcNow;
            record.Outcome = dto.Outcome.Trim();
            record.Notes = dto.Notes?.Trim();

            var old = asset.Status;
            asset.Status = result;

            _dbContext.AssetStatusHistory.Add(
                StatusHistoryWriter.Create(asset, old, result, "Maintenance completed", changedBy));

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return CompleteMaintenanceOutcome.Completed;
        }
    }
}