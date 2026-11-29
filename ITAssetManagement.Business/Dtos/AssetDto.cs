using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class AssetDto
    {
        public int Id { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public DateOnly PurchaseDate { get; set; }
        public decimal PurchaseCost { get; set; }
        public AssetStatus Status { get; set; }
        public int AssetTypeId { get; set; }
        public string? AssetTypeName { get; set; }
    }
}