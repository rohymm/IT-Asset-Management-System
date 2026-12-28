using ITAssetManagement.Business.Dtos;
using ITAssetManagement.Business.Services;
using ITAssetManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITAssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/tags")]
    [Authorize(Roles = Roles.Staff)]
    public class TagsController : ControllerBase
    {
        private readonly TagService _tagService;

        public TagsController(TagService tagService)
        {
            _tagService = tagService;
        }

        [HttpGet]
        public async Task<ActionResult<List<TagDto>>> GetAll(CancellationToken cancellationToken)
        {
            return Ok(await _tagService.GetAllAsync(cancellationToken));
        }
    }
}