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