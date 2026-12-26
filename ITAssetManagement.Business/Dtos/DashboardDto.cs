using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class DashboardDto
    {
        public int TotalAssets { get; set; }
        public Dictionary<string, int> ByStatus { get; set; } = new();
        public Dictionary<string, int> ByType { get; set; } = new();
        public List<RecentMovementDto> RecentMovements { get; set; } = new();
    }

    public class RecentMovementDto
    {
        public int AssetId { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string Event { get; set; } = string.Empty;   // Assigned / Returned
        public int EmployeeId { get; set; }
        public DateTimeOffset At { get; set; }
    }
}