using System.ComponentModel.DataAnnotations;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class CompleteMaintenanceDto
    {
        // No default: the client must say the result (Available or Damaged)
        [Required]
        public AssetStatus? ResultStatus { get; set; }

        [Required, StringLength(300)]
        public string Outcome { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}