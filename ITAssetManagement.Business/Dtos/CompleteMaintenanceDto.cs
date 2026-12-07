using System.ComponentModel.DataAnnotations;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class CompleteMaintenanceDto
    {
        // Available (repaired) or Damaged (not usable)
        [Required]
        public AssetStatus ResultStatus { get; set; } = AssetStatus.Available;

        [Required, StringLength(300)]
        public string Outcome { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}