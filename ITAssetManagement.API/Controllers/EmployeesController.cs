using ITAssetManagement.Business.Dtos;
using ITAssetManagement.Business.Services;
using ITAssetManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITAssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/employees")]
    [Authorize(Roles = Roles.Staff)]
    public class EmployeesController : ControllerBase
    {
        private readonly EmployeeService _employeeService;

        public EmployeesController(EmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        [HttpGet]
        public async Task<ActionResult<List<EmployeeDto>>> GetAll(CancellationToken cancellationToken)
        {
            return Ok(await _employeeService.GetAllAsync(cancellationToken));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EmployeeDto>> GetById(int id, CancellationToken cancellationToken)
        {
            var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
            return employee == null ? NotFound() : Ok(employee);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Managers)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<EmployeeDto>> Create(
            CreateEmployeeDto dto,
            CancellationToken cancellationToken)
        {
            var (outcome, employee) = await _employeeService.CreateAsync(dto, cancellationToken);

            if (outcome == CreateEmployeeOutcome.DuplicateEmail)
            {
                return Problem(statusCode: 409, title: "An employee with this email already exists.");
            }

            return CreatedAtAction(nameof(GetById), new { id = employee!.Id }, employee);
        }
    }
}