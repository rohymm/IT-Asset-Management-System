namespace ITAssetManagement.Business.Dtos
{
    public class AssignmentDto
    {
        public int Id { get; set; }
        public int AssetId { get; set; }
        public int EmployeeId { get; set; }
        public DateTimeOffset AssignedAt { get; set; }
        public DateTimeOffset? ReturnedAt { get; set; }
        public string? Notes { get; set; }
    }
}