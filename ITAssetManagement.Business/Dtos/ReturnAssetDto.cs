using System.ComponentModel.DataAnnotations;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class ReturnAssetDto
    {
        // Condition of the device when IT receives it: Available or Damaged
        [Required]
        public AssetStatus Condition { get; set; } = AssetStatus.Available;

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}