using ITAssetManagement.Business.Dtos;
using ITAssetManagement.Business.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITAssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/assets")]
    public class AssetsController : ControllerBase
    {
        private readonly AssetService _assetService;
        private readonly AssignmentService _assignmentService;
        private readonly ILogger<AssetsController> _logger;

        public AssetsController(
            AssetService assetService,
            AssignmentService assignmentService,
            ILogger<AssetsController> logger)
        {
            _assetService = assetService;
            _assignmentService = assignmentService;
            _logger = logger;
        }

        /// <summary>Search, filter, sort and page the assets.</summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<AssetDto>>> GetAll(
            [FromQuery] AssetQueryParams query,
            CancellationToken cancellationToken)
        {
            var result = await _assetService.GetPagedAsync(query, cancellationToken);
            return Ok(result);
        }

        /// <summary>Get one asset by id.</summary>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AssetDto>> GetById(int id, CancellationToken cancellationToken)
        {
            var asset = await _assetService.GetByIdAsync(id, cancellationToken);

            if (asset == null)
            {
                _logger.LogWarning("Asset {AssetId} was not found", id);
                return NotFound();
            }

            return Ok(asset);
        }

        /// <summary>Register a new asset. Returns 201 with a Location header.</summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AssetDto>> Create(
            CreateAssetDto dto,
            CancellationToken cancellationToken)
        {
            var (outcome, asset) = await _assetService.CreateAsync(dto, cancellationToken);

            switch (outcome)
            {
                case CreateAssetOutcome.AssetTypeNotFound:
                    return BadRequest("Asset type does not exist.");

                case CreateAssetOutcome.DuplicateAssetTag:
                    return Conflict("An asset with this asset tag already exists.");

                case CreateAssetOutcome.DuplicateSerialNumber:
                    return Conflict("An asset with this serial number already exists.");
            }

            _logger.LogInformation("Asset {AssetId} was registered", asset!.Id);

            return CreatedAtAction(nameof(GetById), new { id = asset.Id }, asset);
        }

        /// <summary>Hand an available asset to an active employee.</summary>
        [HttpPost("{id}/assignments")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Assign(
            int id,
            AssignAssetDto dto,
            CancellationToken cancellationToken)
        {
            var (outcome, assignment) = await _assignmentService.AssignAsync(id, dto, cancellationToken);

            switch (outcome)
            {
                case AssignOutcome.AssetNotFound:
                    return NotFound("Asset not found.");

                case AssignOutcome.EmployeeNotFound:
                    return BadRequest("Employee does not exist.");

                case AssignOutcome.EmployeeInactive:
                    return Conflict("The employee is not active.");

                case AssignOutcome.AssetNotAvailable:
                    return Conflict("Only an Available asset can be assigned.");
            }

            _logger.LogInformation("Asset {AssetId} assigned to employee {EmployeeId}", id, dto.EmployeeId);

            return Created($"/api/assets/{id}", assignment);
        }
    }
}