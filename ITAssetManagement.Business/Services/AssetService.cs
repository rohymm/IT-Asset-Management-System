using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Entities;
using ITAssetManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    // Result of a create operation: either the new asset or a reason it failed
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
            var assetType = await _dbContext.AssetTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == dto.AssetTypeId, cancellationToken);

            if (assetType == null)
            {
                return (CreateAssetOutcome.AssetTypeNotFound, null);
            }

            if (await _dbContext.Assets.AnyAsync(a => a.AssetTag == dto.AssetTag, cancellationToken))
            {
                return (CreateAssetOutcome.DuplicateAssetTag, null);
            }

            if (await _dbContext.Assets.AnyAsync(a => a.SerialNumber == dto.SerialNumber, cancellationToken))
            {
                return (CreateAssetOutcome.DuplicateSerialNumber, null);
            }

            var asset = new Asset
            {
                AssetTag = dto.AssetTag.Trim(),
                SerialNumber = dto.SerialNumber.Trim(),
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

        public async Task<AssetDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _dbContext.Assets
                .AsNoTracking()
                .Where(a => a.Id == id)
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
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<PagedResult<AssetDto>> GetPagedAsync(
            AssetQueryParams q,
            CancellationToken cancellationToken)
        {
            // IQueryable: nothing runs against the database until Count/ToList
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

            // Safe sort: only known fields, never the client's raw string
            bool desc = q.SortDir.Equals("desc", StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<Asset> ordered = q.SortBy.ToLower() switch
            {
                "model" => desc ? query.OrderByDescending(a => a.Model) : query.OrderBy(a => a.Model),
                "purchasedate" => desc ? query.OrderByDescending(a => a.PurchaseDate) : query.OrderBy(a => a.PurchaseDate),
                "status" => desc ? query.OrderByDescending(a => a.Status) : query.OrderBy(a => a.Status),
                _ => desc ? query.OrderByDescending(a => a.AssetTag) : query.OrderBy(a => a.AssetTag)
            };

            int totalCount = await query.CountAsync(cancellationToken);

            // Id as a tie-breaker so pages never overlap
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