using Microsoft.AspNetCore.Identity;
using NCC_MMS.Models;

namespace NCC_MMS.Data
{
    public static class ApplicationDbInitializer
    {
        public static async Task Initialize(
            IServiceProvider serviceProvider,
            bool SeedRoles = true,
            bool SeedDefaultUsers = true)
        {
            using var scope = serviceProvider.CreateScope();

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            if (SeedRoles)
            {
                foreach (var roleName in SystemRoles.All)
                {
                    if (!await roleManager.RoleExistsAsync(roleName))
                    {
                        var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                        if (!roleResult.Succeeded)
                        {
                            throw new Exception($"Failed to create role '{roleName}'.");
                        }
                    }
                }
            }

            if (!SeedDefaultUsers)
                return;

            await EnsureUserAsync(
                userManager,
                email: "admin@notlcc.local",
                password: "Pa55w@rd",
                role: SystemRoles.Admin,
                firstName: "System",
                lastName: "Administrator");

            await EnsureUserAsync(
                userManager,
                email: "sales@notlcc.local",
                password: "Pa55w@rd",
                role: SystemRoles.Sales,
                firstName: "Sales",
                lastName: "Staff");

            await EnsureUserAsync(
                userManager,
                email: "finance@notlcc.local",
                password: "Pa55w@rd",
                role: SystemRoles.Finance,
                firstName: "Finance",
                lastName: "Staff");

            await EnsureUserAsync(
                userManager,
                email: "manager@notlcc.local",
                password: "Pa55w@rd",
                role: SystemRoles.Manager,
                firstName: "Communications",
                lastName: "Manager");

            await EnsureUserAsync(
                userManager,
                email: "staff@notlcc.local",
                password: "Pa55w@rd",
                role: SystemRoles.Staff,
                firstName: "General",
                lastName: "Staff");

            await EnsureUserAsync(
    userManager,
    email: "demo.member@notlcc.local",
    password: "Pa55w@rd",
    role: SystemRoles.Member,
    firstName: "Demo",
    lastName: "Member");
        }

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string role,
            string firstName,
            string lastName)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = firstName,
                    LastName = lastName,
                    IsActive = true,
                    CreatedOn = DateTime.Now
                };

                var createResult = await userManager.CreateAsync(user, password);

                if (!createResult.Succeeded)
                {
                    var errors = string.Join(" | ", createResult.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to create default user '{email}'. {errors}");
                }
            }

            if (!user.IsActive)
            {
                user.IsActive = true;
                await userManager.UpdateAsync(user);
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                var roles = await userManager.GetRolesAsync(user);
                if (roles.Any())
                {
                    await userManager.RemoveFromRolesAsync(user, roles);
                }

                var addRoleResult = await userManager.AddToRoleAsync(user, role);
                if (!addRoleResult.Succeeded)
                {
                    var errors = string.Join(" | ", addRoleResult.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to assign role '{role}' to '{email}'. {errors}");
                }
            }
        }
    }
}