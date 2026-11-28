namespace ITAssetManagement.Domain.Entities
{
    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public List<AssetTagLink> AssetTagLinks { get; set; } = new();
    }
}