using System.ComponentModel.DataAnnotations;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Dtos
{
    public class AssetQueryParams
    {
        public string? Search { get; set; }
        public int? AssetTypeId { get; set; }
        public AssetStatus? Status { get; set; }
        public string? Tag { get; set; }

        // Nullable: empty or missing falls back to the default
        public string? SortBy { get; set; }
        public string? SortDir { get; set; }

        [Range(1, 100000)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 10;
    }
}