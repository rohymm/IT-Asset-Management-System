using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Business.Dtos
{
    public class AddTagDto
    {
        [Required, StringLength(50, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;
    }
}