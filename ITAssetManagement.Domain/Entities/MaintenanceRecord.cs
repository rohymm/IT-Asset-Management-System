using System;

namespace ITAssetManagement.Domain.Entities
{
    public class MaintenanceRecord
    {
        public int Id { get; set; }

        public int AssetId { get; set; }
        public Asset? Asset { get; set; }

        public string IssueDescription { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public string? Notes { get; set; }
        public string? Outcome { get; set; }
    }
}