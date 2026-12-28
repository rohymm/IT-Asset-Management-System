using ITAssetManagement.Business.Dtos;
using ITAssetManagement.Business.Services;
using ITAssetManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITAssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/assets")]
    [Authorize(Roles = Roles.Staff)]
    public class AssetsController : ControllerBase
    {
        private readonly AssetService _assetService;
        private readonly AssignmentService _assignmentService;
        private readonly MaintenanceService _maintenanceService;
        private readonly AssetLifecycleService _lifecycleService;
        private readonly TagService _tagService;
        private readonly ILogger<AssetsController> _logger;

        public AssetsController(
            AssetService assetService,
            AssignmentService assignmentService,
            MaintenanceService maintenanceService,
            AssetLifecycleService lifecycleService,
            TagService tagService,
            ILogger<AssetsController> logger)
        {
            _assetService = assetService;
            _assignmentService = assignmentService;
            _maintenanceService = maintenanceService;
            _lifecycleService = lifecycleService;
            _tagService = tagService;
            _logger = logger;
        }

        // The signed-in user's email, read from the JWT token
        private string CurrentUser => User.Identity?.Name ?? "unknown";

        // One place to build ProblemDetails error responses
        private ObjectResult Fail(int status, string title)
        {
            return Problem(statusCode: status, title: title);
        }

        /// <summary>Search, filter, sort and page the assets.</summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<AssetDto>>> GetAll(
            [FromQuery] AssetQueryParams query, CancellationToken cancellationToken)
        {
            return Ok(await _assetService.GetPagedAsync(query, cancellationToken));
        }

        /// <summary>Get one asset with its current holder and full history.</summary>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AssetDetailsDto>> GetById(int id, CancellationToken cancellationToken)
        {
            var asset = await _assetService.GetDetailsAsync(id, cancellationToken);
            if (asset == null)
            {
                _logger.LogWarning("Asset {AssetId} was not found", id);
                return NotFound();
            }
            return Ok(asset);
        }

        /// <summary>Register a new asset. Returns 201 with a Location header.</summary>
        [HttpPost]
        [Authorize(Roles = Roles.Managers)]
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
                    return Fail(400, "Asset type does not exist.");
                case CreateAssetOutcome.DuplicateAssetTag:
                    return Fail(409, "An asset with this asset tag already exists.");
                case CreateAssetOutcome.DuplicateSerialNumber:
                    return Fail(409, "An asset with this serial number already exists.");
            }

            _logger.LogInformation("Asset {AssetId} was registered by {User}", asset!.Id, CurrentUser);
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
            var (outcome, assignment) = await _assignmentService.AssignAsync(
                id, dto, CurrentUser, cancellationToken);

            switch (outcome)
            {
                case AssignOutcome.AssetNotFound:
                    return Fail(404, "Asset not found.");
                case AssignOutcome.EmployeeNotFound:
                    return Fail(400, "Employee does not exist.");
                case AssignOutcome.EmployeeInactive:
                    return Fail(409, "The employee is not active.");
                case AssignOutcome.AssetNotAvailable:
                    return Fail(409, "Only an Available asset can be assigned.");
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
            var outcome = await _assignmentService.ReturnAsync(
                id, dto, CurrentUser, cancellationToken);

            switch (outcome)
            {
                case ReturnOutcome.AssetNotFound:
                    return Fail(404, "Asset not found.");
                case ReturnOutcome.InvalidCondition:
                    return Fail(400, "Condition must be Available or Damaged.");
                case ReturnOutcome.NoOpenAssignment:
                    return Fail(409, "This asset has no open assignment.");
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
            var (outcome, assignment) = await _assignmentService.TransferAsync(
                id, dto, CurrentUser, cancellationToken);

            switch (outcome)
            {
                case TransferOutcome.AssetNotFound:
                    return Fail(404, "Asset not found.");
                case TransferOutcome.EmployeeNotFound:
                    return Fail(400, "Target employee does not exist.");
                case TransferOutcome.EmployeeInactive:
                    return Fail(409, "The target employee is not active.");
                case TransferOutcome.SameEmployee:
                    return Fail(409, "The asset is already assigned to this employee.");
                case TransferOutcome.AssetNotAssigned:
                case TransferOutcome.NoOpenAssignment:
                    return Fail(409, "Only an assigned asset can be transferred.");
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
            var (outcome, recordId) = await _maintenanceService.StartAsync(
                id, dto, CurrentUser, cancellationToken);

            switch (outcome)
            {
                case StartMaintenanceOutcome.AssetNotFound:
                    return Fail(404, "Asset not found.");
                case StartMaintenanceOutcome.AlreadyInMaintenance:
                    return Fail(409, "The asset is already under maintenance.");
                case StartMaintenanceOutcome.InvalidStatus:
                    return Fail(409, "Only an Available or Damaged asset can go to maintenance.");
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
            var outcome = await _maintenanceService.CompleteAsync(
                id, recordId, dto, CurrentUser, cancellationToken);

            switch (outcome)
            {
                case CompleteMaintenanceOutcome.NotFound:
                    return Fail(404, "Maintenance record not found.");
                case CompleteMaintenanceOutcome.InvalidResult:
                    return Fail(400, "ResultStatus must be Available or Damaged.");
                case CompleteMaintenanceOutcome.AlreadyCompleted:
                    return Fail(409, "This maintenance job is already completed.");
            }

            _logger.LogInformation("Maintenance {RecordId} completed for asset {AssetId}", recordId, id);
            return NoContent();
        }

        /// <summary>Report a device lost or damaged, or record that a lost device was found.</summary>
        [HttpPost("{id}/status")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ChangeStatus(
            int id, ChangeStatusDto dto, CancellationToken cancellationToken)
        {
            var outcome = await _lifecycleService.ChangeStatusAsync(
                id, dto, CurrentUser, cancellationToken);

            switch (outcome)
            {
                case ChangeStatusOutcome.NotFound:
                    return Fail(404, "Asset not found.");
                case ChangeStatusOutcome.InvalidTransition:
                    return Fail(409, "This status change is not allowed for the asset's current state.");
            }

            _logger.LogInformation("Asset {AssetId} status changed to {Status}", id, dto.NewStatus);
            return NoContent();
        }

        /// <summary>Retire an asset (final state).</summary>
        [HttpPost("{id}/retire")]
        [Authorize(Roles = Roles.Managers)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Retire(
            int id, RetireAssetDto dto, CancellationToken cancellationToken)
        {
            var outcome = await _lifecycleService.RetireAsync(
                id, dto, CurrentUser, cancellationToken);

            switch (outcome)
            {
                case RetireOutcome.NotFound:
                    return Fail(404, "Asset not found.");
                case RetireOutcome.InvalidStatus:
                    return Fail(409, "Only an Available, Damaged or Lost asset can be retired.");
                case RetireOutcome.HasOpenAssignment:
                    return Fail(409, "Close the open assignment before retiring the asset.");
                case RetireOutcome.HasOpenMaintenance:
                    return Fail(409, "Complete the open maintenance job before retiring the asset.");
            }

            _logger.LogInformation("Asset {AssetId} was retired", id);
            return NoContent();
        }

        /// <summary>Add a tag to an asset (the tag is created if it does not exist).</summary>
        [HttpPost("{id}/tags")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> AddTag(
            int id, AddTagDto dto, CancellationToken cancellationToken)
        {
            var outcome = await _tagService.AddToAssetAsync(id, dto, cancellationToken);

            switch (outcome)
            {
                case AddTagOutcome.AssetNotFound:
                    return Fail(404, "Asset not found.");
                case AddTagOutcome.AlreadyTagged:
                    return Fail(409, "The asset already has this tag.");
            }

            return NoContent();
        }
    }
}