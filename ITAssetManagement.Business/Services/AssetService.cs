using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Entities;
using ITAssetManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public enum CreateAssetOutcome
    {
        Created,
        AssetTypeNotFound,
        DuplicateAssetTag,
        DuplicateSerialNumber
    }

    public class AssetService
    {
        private readonly AssetManagementDbContext _dbContext;

        public AssetService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(CreateAssetOutcome Outcome, AssetDto? Asset)> CreateAsync(
            CreateAssetDto dto,
            CancellationToken cancellationToken)
        {
            // Trim once, use the same values for the lookup and for saving
            var assetTag = dto.AssetTag.Trim();
            var serialNumber = dto.SerialNumber.Trim();

            var assetType = await _dbContext.AssetTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == dto.AssetTypeId, cancellationToken);

            if (assetType == null)
            {
                return (CreateAssetOutcome.AssetTypeNotFound, null);
            }

            if (await _dbContext.Assets.AnyAsync(a => a.AssetTag == assetTag, cancellationToken))
            {
                return (CreateAssetOutcome.DuplicateAssetTag, null);
            }

            if (await _dbContext.Assets.AnyAsync(a => a.SerialNumber == serialNumber, cancellationToken))
            {
                return (CreateAssetOutcome.DuplicateSerialNumber, null);
            }

            var asset = new Asset
            {
                AssetTag = assetTag,
                SerialNumber = serialNumber,
                Manufacturer = dto.Manufacturer.Trim(),
                Model = dto.Model.Trim(),
                PurchaseDate = dto.PurchaseDate,
                PurchaseCost = dto.PurchaseCost,
                Status = AssetStatus.Available,
                AssetTypeId = dto.AssetTypeId
            };

            _dbContext.Assets.Add(asset);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return (CreateAssetOutcome.Created, ToDto(asset, assetType.Name));
        }

        public async Task<AssetDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken)
        {
            var asset = await _dbContext.Assets
                .AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => new AssetDetailsDto
                {
                    Id = a.Id,
                    AssetTag = a.AssetTag,
                    SerialNumber = a.SerialNumber,
                    Manufacturer = a.Manufacturer,
                    Model = a.Model,
                    PurchaseDate = a.PurchaseDate,
                    PurchaseCost = a.PurchaseCost,
                    Status = a.Status,
                    AssetTypeId = a.AssetTypeId,
                    AssetTypeName = a.AssetType!.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (asset == null) return null;

            asset.Tags = await _dbContext.AssetTagLinks
                .AsNoTracking()
                .Where(l => l.AssetId == id)
                .Select(l => l.Tag.Name)
                .OrderBy(n => n)
                .ToListAsync(cancellationToken);

            asset.Assignments = await _dbContext.Assignments
                .AsNoTracking()
                .Where(a => a.AssetId == id)
                .OrderByDescending(a => a.AssignedAt)
                .Select(a => new AssignmentHistoryDto
                {
                    Id = a.Id,
                    EmployeeId = a.EmployeeId,
                    EmployeeName = a.Employee!.FullName,
                    AssignedAt = a.AssignedAt,
                    ReturnedAt = a.ReturnedAt,
                    Notes = a.Notes
                })
                .ToListAsync(cancellationToken);

            // The open assignment (ReturnedAt is null) is the current holder
            var open = asset.Assignments.FirstOrDefault(a => a.ReturnedAt == null);
            if (open != null)
            {
                asset.CurrentHolder = new CurrentHolderDto
                {
                    EmployeeId = open.EmployeeId,
                    FullName = open.EmployeeName,
                    AssignedAt = open.AssignedAt
                };
            }

            asset.Maintenance = await _dbContext.MaintenanceRecords
                .AsNoTracking()
                .Where(m => m.AssetId == id)
                .OrderByDescending(m => m.StartedAt)
                .Select(m => new MaintenanceHistoryDto
                {
                    Id = m.Id,
                    IssueDescription = m.IssueDescription,
                    StartedAt = m.StartedAt,
                    CompletedAt = m.CompletedAt,
                    Outcome = m.Outcome,
                    Notes = m.Notes
                })
                .ToListAsync(cancellationToken);

            asset.StatusHistory = await _dbContext.AssetStatusHistory
                .AsNoTracking()
                .Where(h => h.AssetId == id)
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new StatusHistoryDto
                {
                    OldStatus = h.OldStatus,
                    NewStatus = h.NewStatus,
                    ChangedAt = h.ChangedAt,
                    ChangedBy = h.ChangedBy,
                    Reason = h.Reason
                })
                .ToListAsync(cancellationToken);

            return asset;
        }

        public async Task<PagedResult<AssetDto>> GetPagedAsync(
            AssetQueryParams q,
            CancellationToken cancellationToken)
        {
            IQueryable<Asset> query = _dbContext.Assets.AsNoTracking();

            if (q.AssetTypeId.HasValue)
            {
                query = query.Where(a => a.AssetTypeId == q.AssetTypeId.Value);
            }

            if (q.Status.HasValue)
            {
                query = query.Where(a => a.Status == q.Status.Value);
            }

            if (!string.IsNullOrWhiteSpace(q.Tag))
            {
                var tag = q.Tag.Trim();
                query = query.Where(a => a.AssetTagLinks.Any(l => l.Tag.Name == tag));
            }

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var term = q.Search.Trim();
                query = query.Where(a =>
                    a.AssetTag.Contains(term) ||
                    a.SerialNumber.Contains(term) ||
                    a.Model.Contains(term));
            }

            // Empty or missing values use the defaults (assettag, asc)
            bool desc = string.Equals(q.SortDir?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);
            var sortBy = (q.SortBy ?? string.Empty).Trim().ToLowerInvariant();

            IOrderedQueryable<Asset> ordered = sortBy switch
            {
                "model" => desc ? query.OrderByDescending(a => a.Model) : query.OrderBy(a => a.Model),
                "purchasedate" => desc ? query.OrderByDescending(a => a.PurchaseDate) : query.OrderBy(a => a.PurchaseDate),
                "status" => desc ? query.OrderByDescending(a => a.Status) : query.OrderBy(a => a.Status),
                _ => desc ? query.OrderByDescending(a => a.AssetTag) : query.OrderBy(a => a.AssetTag)
            };

            int totalCount = await query.CountAsync(cancellationToken);

            var items = await ordered
                .ThenBy(a => a.Id)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .Select(a => new AssetDto
                {
                    Id = a.Id,
                    AssetTag = a.AssetTag,
                    SerialNumber = a.SerialNumber,
                    Manufacturer = a.Manufacturer,
                    Model = a.Model,
                    PurchaseDate = a.PurchaseDate,
                    PurchaseCost = a.PurchaseCost,
                    Status = a.Status,
                    AssetTypeId = a.AssetTypeId,
                    AssetTypeName = a.AssetType!.Name
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<AssetDto>
            {
                Items = items,
                Page = q.Page,
                PageSize = q.PageSize,
                TotalCount = totalCount
            };
        }

        private static AssetDto ToDto(Asset asset, string assetTypeName)
        {
            return new AssetDto
            {
                Id = asset.Id,
                AssetTag = asset.AssetTag,
                SerialNumber = asset.SerialNumber,
                Manufacturer = asset.Manufacturer,
                Model = asset.Model,
                PurchaseDate = asset.PurchaseDate,
                PurchaseCost = asset.PurchaseCost,
                Status = asset.Status,
                AssetTypeId = asset.AssetTypeId,
                AssetTypeName = assetTypeName
            };
        }
    }
}