using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public class AssetTypeService
    {
        private readonly AssetManagementDbContext _dbContext;

        public AssetTypeService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<List<AssetType>> GetAllAsync(CancellationToken cancellationToken)
        {
            return _dbContext.AssetTypes
                .AsNoTracking()
                .OrderBy(assetType => assetType.Name)
                .ToListAsync(cancellationToken);
        }
    }
}