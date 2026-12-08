using System.ComponentModel.DataAnnotations;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class ChangeStatusDto
    {
        // Allowed: Lost, Damaged, or Available (a Lost asset that was found)
        [Required]
        public AssetStatus NewStatus { get; set; }

        [Required, StringLength(300, MinimumLength = 3)]
        public string Reason { get; set; } = string.Empty;
    }
}