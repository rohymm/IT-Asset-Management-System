using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Business.Dtos
{
    public class CreateAssetDto
    {
        [Required, StringLength(50, MinimumLength = 2)]
        public string AssetTag { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 2)]
        public string SerialNumber { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Manufacturer { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Model { get; set; } = string.Empty;

        public DateOnly PurchaseDate { get; set; }

        [Range(0.01, 10000000)]
        public decimal PurchaseCost { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "AssetTypeId is required")]
        public int AssetTypeId { get; set; }
    }
}