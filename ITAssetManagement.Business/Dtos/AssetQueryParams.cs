using System.ComponentModel.DataAnnotations;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class AssetQueryParams
    {
        // Search in asset tag, serial number, model
        public string? Search { get; set; }

        public int? AssetTypeId { get; set; }

        public AssetStatus? Status { get; set; }

        // Filter by tag name
        public string? Tag { get; set; }

        // Allowed values: assettag, model, purchasedate, status
        public string SortBy { get; set; } = "assettag";

        // asc or desc
        public string SortDir { get; set; } = "asc";

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 10;
    }
}