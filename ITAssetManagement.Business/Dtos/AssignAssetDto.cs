using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Business.Dtos
{
    public class AssignAssetDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "EmployeeId is required")]
        public int EmployeeId { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}