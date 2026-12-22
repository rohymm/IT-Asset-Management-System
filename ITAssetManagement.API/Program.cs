using ITAssetManagement.API.Middleware;
using ITAssetManagement.Business.Services;
using ITAssetManagement.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ITAssetManagement.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString =
                builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' was not found.");

            builder.Services.AddDbContext<AssetManagementDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddScoped<AssetTypeService>();
            builder.Services.AddScoped<AssetService>();
            builder.Services.AddScoped<EmployeeService>();
            builder.Services.AddScoped<AssignmentService>();
            builder.Services.AddScoped<MaintenanceService>();
            builder.Services.AddScoped<AssetLifecycleService>();
            builder.Services.AddScoped<TagService>();
            builder.Services.AddScoped<DashboardService>();

            // Order matters: the concurrency handler runs first, the global one is the fallback
            builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    // Accept and return enums as text ("Available") instead of numbers
                    options.JsonSerializerOptions.Converters.Add(
                        new System.Text.Json.Serialization.JsonStringEnumConverter());
                });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            // Must be first, so it catches exceptions from everything after it
            app.UseExceptionHandler();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseAuthorization();

            app.MapControllers();
            app.Run();
        }
    }
}