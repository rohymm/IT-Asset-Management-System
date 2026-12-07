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
        private readonly MaintenanceService _maintenanceService;
        private readonly ILogger<AssetsController> _logger;

        public AssetsController(
            AssetService assetService,
            AssignmentService assignmentService,
            MaintenanceService maintenanceService,
            ILogger<AssetsController> logger)
        {
            _assetService = assetService;
            _assignmentService = assignmentService;
            _maintenanceService = maintenanceService;
            _logger = logger;
        }

        /// <summary>Search, filter, sort and page the assets.</summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<AssetDto>>> GetAll(
            [FromQuery] AssetQueryParams query, CancellationToken cancellationToken)
        {
            return Ok(await _assetService.GetPagedAsync(query, cancellationToken));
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
            CreateAssetDto dto, CancellationToken cancellationToken)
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
            int id, AssignAssetDto dto, CancellationToken cancellationToken)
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

        /// <summary>Record a return and the condition of the device.</summary>
        [HttpPost("{id}/return")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Return(
            int id, ReturnAssetDto dto, CancellationToken cancellationToken)
        {
            var outcome = await _assignmentService.ReturnAsync(id, dto, cancellationToken);

            switch (outcome)
            {
                case ReturnOutcome.AssetNotFound:
                    return NotFound("Asset not found.");
                case ReturnOutcome.InvalidCondition:
                    return BadRequest("Condition must be Available or Damaged.");
                case ReturnOutcome.NoOpenAssignment:
                    return Conflict("This asset has no open assignment.");
            }

            _logger.LogInformation("Asset {AssetId} was returned", id);
            return NoContent();
        }

        /// <summary>Transfer an asset to another employee in one operation.</summary>
        [HttpPost("{id}/transfer")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Transfer(
            int id, TransferAssetDto dto, CancellationToken cancellationToken)
        {
            var (outcome, assignment) = await _assignmentService.TransferAsync(id, dto, cancellationToken);

            switch (outcome)
            {
                case TransferOutcome.AssetNotFound:
                    return NotFound("Asset not found.");
                case TransferOutcome.EmployeeNotFound:
                    return BadRequest("Target employee does not exist.");
                case TransferOutcome.EmployeeInactive:
                    return Conflict("The target employee is not active.");
                case TransferOutcome.SameEmployee:
                    return Conflict("The asset is already assigned to this employee.");
                case TransferOutcome.AssetNotAssigned:
                case TransferOutcome.NoOpenAssignment:
                    return Conflict("Only an assigned asset can be transferred.");
            }

            _logger.LogInformation("Asset {AssetId} transferred to employee {EmployeeId}", id, dto.ToEmployeeId);
            return Created($"/api/assets/{id}", assignment);
        }

        /// <summary>Start a maintenance job.</summary>
        [HttpPost("{id}/maintenance")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> StartMaintenance(
            int id, StartMaintenanceDto dto, CancellationToken cancellationToken)
        {
            var (outcome, recordId) = await _maintenanceService.StartAsync(id, dto, cancellationToken);

            switch (outcome)
            {
                case StartMaintenanceOutcome.AssetNotFound:
                    return NotFound("Asset not found.");
                case StartMaintenanceOutcome.AlreadyInMaintenance:
                    return Conflict("The asset is already under maintenance.");
                case StartMaintenanceOutcome.InvalidStatus:
                    return Conflict("Only an Available or Damaged asset can go to maintenance.");
            }

            _logger.LogInformation("Maintenance {RecordId} started for asset {AssetId}", recordId, id);
            return Created($"/api/assets/{id}", new { recordId });
        }

        /// <summary>Finish a maintenance job and record its outcome.</summary>
        [HttpPost("{id}/maintenance/{recordId}/complete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CompleteMaintenance(
            int id, int recordId, CompleteMaintenanceDto dto, CancellationToken cancellationToken)
        {
            var outcome = await _maintenanceService.CompleteAsync(id, recordId, dto, cancellationToken);

            switch (outcome)
            {
                case CompleteMaintenanceOutcome.NotFound:
                    return NotFound("Maintenance record not found.");
                case CompleteMaintenanceOutcome.InvalidResult:
                    return BadRequest("ResultStatus must be Available or Damaged.");
                case CompleteMaintenanceOutcome.AlreadyCompleted:
                    return Conflict("This maintenance job is already completed.");
            }

            _logger.LogInformation("Maintenance {RecordId} completed for asset {AssetId}", recordId, id);
            return NoContent();
        }
    }
}