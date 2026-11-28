using ITAssetManagement.Business.Services;
using ITAssetManagement.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ITAssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/asset-types")]
    public class AssetTypesController : ControllerBase
    {
        private readonly AssetTypeService _assetTypeService;

        public AssetTypesController(AssetTypeService assetTypeService)
        {
            _assetTypeService = assetTypeService;
        }

        [HttpGet]
        public async Task<ActionResult<List<AssetType>>> GetAll(
            CancellationToken cancellationToken)
        {
            var assetTypes = await _assetTypeService.GetAllAsync(cancellationToken);
            return Ok(assetTypes);
        }
    }
}