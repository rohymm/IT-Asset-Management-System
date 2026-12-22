using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class AssetDetailsDto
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

        // Who holds the asset now (null if nobody)
        public CurrentHolderDto? CurrentHolder { get; set; }

        public List<string> Tags { get; set; } = new();
        public List<AssignmentHistoryDto> Assignments { get; set; } = new();
        public List<MaintenanceHistoryDto> Maintenance { get; set; } = new();
        public List<StatusHistoryDto> StatusHistory { get; set; } = new();
    }

    public class CurrentHolderDto
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateTimeOffset AssignedAt { get; set; }
    }

    public class AssignmentHistoryDto
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DateTimeOffset AssignedAt { get; set; }
        public DateTimeOffset? ReturnedAt { get; set; }
        public string? Notes { get; set; }
    }

    public class MaintenanceHistoryDto
    {
        public int Id { get; set; }
        public string IssueDescription { get; set; } = string.Empty;
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public string? Outcome { get; set; }
        public string? Notes { get; set; }
    }

    public class StatusHistoryDto
    {
        public AssetStatus OldStatus { get; set; }
        public AssetStatus NewStatus { get; set; }
        public DateTimeOffset ChangedAt { get; set; }
        public string ChangedBy { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }
}