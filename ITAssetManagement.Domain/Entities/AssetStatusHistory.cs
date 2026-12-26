using System;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Domain.Entities
{
    public class AssetStatusHistory
    {
        public int Id { get; set; }

        public int AssetId { get; set; }
        public Asset? Asset { get; set; }

        public AssetStatus OldStatus { get; set; }
        public AssetStatus NewStatus { get; set; }
        public DateTimeOffset ChangedAt { get; set; }
        public string ChangedBy { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }
}