namespace ITAssetManagement.Domain.Entities
{
    // Join entity for the many-to-many relationship between Asset and Tag
    public class AssetTagLink
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int TagId { get; set; }
        public Tag Tag { get; set; } = null!;
    }
}