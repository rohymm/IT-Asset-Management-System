using System;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Domain.Entities
{
    public class Asset
    {
        public int Id { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public DateOnly PurchaseDate { get; set; }
        public decimal PurchaseCost { get; set; }
        public AssetStatus Status { get; set; } = AssetStatus.Available;

        public int AssetTypeId { get; set; }
        public AssetType? AssetType { get; set; }

        public List<AssetTagLink> AssetTagLinks { get; set; } = new();
    }
}