using ITAssetManagement.Business.Dtos;
using ITAssetManagement.DataAccess;
using ITAssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.Business.Services
{
    public enum CreateEmployeeOutcome
    {
        Created,
        DuplicateEmail
    }

    public class EmployeeService
    {
        private readonly AssetManagementDbContext _dbContext;

        public EmployeeService(AssetManagementDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(CreateEmployeeOutcome Outcome, EmployeeDto? Employee)> CreateAsync(
            CreateEmployeeDto dto,
            CancellationToken cancellationToken)
        {
            var email = dto.Email.Trim();

            if (await _dbContext.Employees.AnyAsync(e => e.Email == email, cancellationToken))
            {
                return (CreateEmployeeOutcome.DuplicateEmail, null);
            }

            var employee = new Employee
            {
                FullName = dto.FullName.Trim(),
                Email = email,
                IsActive = true
            };

            _dbContext.Employees.Add(employee);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return (CreateEmployeeOutcome.Created, ToDto(employee));
        }

        public async Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await _dbContext.Employees
                .AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new EmployeeDto
                {
                    Id = e.Id,
                    FullName = e.FullName,
                    Email = e.Email,
                    IsActive = e.IsActive
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<List<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _dbContext.Employees
                .AsNoTracking()
                .OrderBy(e => e.FullName)
                .Select(e => new EmployeeDto
                {
                    Id = e.Id,
                    FullName = e.FullName,
                    Email = e.Email,
                    IsActive = e.IsActive
                })
                .ToListAsync(cancellationToken);
        }

        private static EmployeeDto ToDto(Employee e) => new()
        {
            Id = e.Id,
            FullName = e.FullName,
            Email = e.Email,
            IsActive = e.IsActive
        };
    }
}