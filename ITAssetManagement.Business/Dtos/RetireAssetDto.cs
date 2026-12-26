using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Business.Dtos
{
    public class RetireAssetDto
    {
        [Required, StringLength(300, MinimumLength = 3)]
        public string Reason { get; set; } = string.Empty;
    }
}