using ITAssetManagement.Domain.Constants;
using Microsoft.AspNetCore.Identity;

namespace ITAssetManagement.API.Security
{
    // Creates the 4 roles and one test user per role when the app starts
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

            foreach (var role in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            await EnsureUserAsync(userManager, "admin@company.com", "Admin@123", Roles.Administrator);
            await EnsureUserAsync(userManager, "supervisor@company.com", "Super@123", Roles.ITSupervisor);
            await EnsureUserAsync(userManager, "support@company.com", "Support@123", Roles.ITSupport);
            await EnsureUserAsync(userManager, "employee@company.com", "Employee@123", Roles.Employee);
        }

        private static async Task EnsureUserAsync(
            UserManager<IdentityUser> userManager, string email, string password, string role)
        {
            if (await userManager.FindByEmailAsync(email) != null)
            {
                return;
            }

            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }
}