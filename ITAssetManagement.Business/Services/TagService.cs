using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public enum AddTagOutcome
    {
        Added,
        AssetNotFound,
        AlreadyTagged
    }

    public class TagService
    {
        private readonly AssetManagementDbContext _dbContext;

        public TagService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<List<TagDto>> GetAllAsync(CancellationToken cancellationToken)
        {
            return _dbContext.Tags
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new TagDto { Id = t.Id, Name = t.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<AddTagOutcome> AddToAssetAsync(
            int assetId, AddTagDto dto, CancellationToken cancellationToken)
        {
            if (!await _dbContext.Assets.AnyAsync(a => a.Id == assetId, cancellationToken))
                return AddTagOutcome.AssetNotFound;

            var name = dto.Name.Trim();

            // Reuse the tag if it already exists, otherwise create it
            var tag = await _dbContext.Tags.FirstOrDefaultAsync(t => t.Name == name, cancellationToken);
            if (tag == null)
            {
                tag = new Tag { Name = name };
                _dbContext.Tags.Add(tag);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            bool linked = await _dbContext.AssetTagLinks
                .AnyAsync(l => l.AssetId == assetId && l.TagId == tag.Id, cancellationToken);
            if (linked) return AddTagOutcome.AlreadyTagged;

            _dbContext.AssetTagLinks.Add(new AssetTagLink { AssetId = assetId, TagId = tag.Id });
            await _dbContext.SaveChangesAsync(cancellationToken);

            return AddTagOutcome.Added;
        }
    }
}