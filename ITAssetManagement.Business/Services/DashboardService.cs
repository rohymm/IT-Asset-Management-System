using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public class DashboardService
    {
        private readonly AssetManagementDbContext _dbContext;

        public DashboardService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken)
        {
            var dto = new DashboardDto
            {
                TotalAssets = await _dbContext.Assets.CountAsync(cancellationToken)
            };

            var byStatus = await _dbContext.Assets
                .AsNoTracking()
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);
            foreach (var row in byStatus) dto.ByStatus[row.Status.ToString()] = row.Count;

            var byType = await _dbContext.Assets
                .AsNoTracking()
                .GroupBy(a => a.AssetType!.Name)
                .Select(g => new { Type = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);
            foreach (var row in byType) dto.ByType[row.Type] = row.Count;

            // Latest 10 handovers and returns (assignments carry both events)
            var assigned = await _dbContext.Assignments
                .AsNoTracking()
                .OrderByDescending(a => a.AssignedAt)
                .Take(10)
                .Select(a => new RecentMovementDto
                {
                    AssetId = a.AssetId,
                    AssetTag = a.Asset!.AssetTag,
                    Event = "Assigned",
                    EmployeeId = a.EmployeeId,
                    At = a.AssignedAt
                })
                .ToListAsync(cancellationToken);

            var returned = await _dbContext.Assignments
                .AsNoTracking()
                .Where(a => a.ReturnedAt != null)
                .OrderByDescending(a => a.ReturnedAt)
                .Take(10)
                .Select(a => new RecentMovementDto
                {
                    AssetId = a.AssetId,
                    AssetTag = a.Asset!.AssetTag,
                    Event = "Returned",
                    EmployeeId = a.EmployeeId,
                    At = a.ReturnedAt!.Value
                })
                .ToListAsync(cancellationToken);

            dto.RecentMovements = assigned.Concat(returned)
                .OrderByDescending(m => m.At)
                .Take(10)
                .ToList();

            return dto;
        }
    }
}