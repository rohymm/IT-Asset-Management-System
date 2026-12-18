using System.ComponentModel.DataAnnotations;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class ReturnAssetDto
    {
        // No default: the client must say the condition (Available or Damaged)
        [Required]
        public AssetStatus? Condition { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}