using System.ComponentModel.DataAnnotations;

namespace ITAssetManagement.Business.Dtos
{
    public class StartMaintenanceDto
    {
        [Required, StringLength(500, MinimumLength = 3)]
        public string IssueDescription { get; set; } = string.Empty;
    }
}