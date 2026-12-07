using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Business.Dtos
{
    public class TransferAssetDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "ToEmployeeId is required")]
        public int ToEmployeeId { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}