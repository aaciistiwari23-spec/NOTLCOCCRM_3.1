using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NCC_MMS.Models;
using NCC_MMS.ViewModels;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class RoleManagementController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public RoleManagementController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IActionResult> Index()
        {
            var vm = await BuildVM();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(RoleManagementVM vm, string actionButton, string? targetUserId)
        {
            await EnsureRolesAsync();

            if (actionButton == "CreateRole")
            {
                ModelState.AddModelError("", "Custom role creation is disabled. Use the predefined system roles only.");
            }
            else if (actionButton == "AddRole")
            {
                if (string.IsNullOrWhiteSpace(vm.UserId) || string.IsNullOrWhiteSpace(vm.RoleName))
                {
                    ModelState.AddModelError("", "Please select both a user and a role.");
                }
                else
                {
                    var user = await _userManager.FindByIdAsync(vm.UserId??"");

                    if (user != null && string.Equals(user.Email, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        ModelState.AddModelError("", "Security Policy: You cannot modify roles for your own account to prevent accidental lockout.");
                        return View(await BuildVM(vm));
                    }
                    if (user == null)
                    {
                        ModelState.AddModelError("", "Selected user was not found.");
                    }
                    else if (await _userManager.IsInRoleAsync(user, SystemRoles.Member))
                    {
                        ModelState.AddModelError("", "Member portal users cannot be assigned internal staff roles here.");
                    }
                    else if (await _userManager.IsInRoleAsync(user, vm.RoleName))
                    {
                        ModelState.AddModelError("", "That user already has the selected role.");
                    }
                    else
                    {
                        var currentRoles = await _userManager.GetRolesAsync(user);
                        var internalRoles = currentRoles.Where(r => r != SystemRoles.Member).ToList();

                        if (internalRoles.Any())
                        {
                            await _userManager.RemoveFromRolesAsync(user, internalRoles);
                        }

                        await _userManager.AddToRoleAsync(user, vm.RoleName);
                        TempData["Success"] = "Role assigned successfully.";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }
            else if (actionButton == "RemoveRole")
            {
                if (string.IsNullOrWhiteSpace(vm.UserId) || string.IsNullOrWhiteSpace(vm.RoleName))
                {
                    ModelState.AddModelError("", "Please select both a user and a role.");
                }
                else
                {
                    var user = await _userManager.FindByIdAsync(vm.UserId);
                    if (user == null)
                    {
                        ModelState.AddModelError("", "Selected user was not found.");
                    }
                    else if (!await _userManager.IsInRoleAsync(user, vm.RoleName))
                    {
                        ModelState.AddModelError("", "That user does not currently have the selected role.");
                    }
                    else
                    {
                        if (vm.RoleName == SystemRoles.Admin)
                        {
                            if (string.Equals(user.Email, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
                            {
                                ModelState.AddModelError("", "Security Exception: You cannot remove the Admin role from your own account.");
                                return View(await BuildVM(vm));
                            }

                            int adminCount = 0;
                            foreach (var existingUser in _userManager.Users.ToList())
                            {
                                if (await _userManager.IsInRoleAsync(existingUser, SystemRoles.Admin))
                                {
                                    adminCount++;
                                }
                            }

                            if (adminCount <= 1)
                            {
                                ModelState.AddModelError("", "You cannot remove the last remaining admin role.");
                                return View(await BuildVM(vm));
                            }
                        }

                        await _userManager.RemoveFromRoleAsync(user, vm.RoleName);
                        TempData["Success"] = "Role removed successfully.";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }
            else if (actionButton == "ToggleActive")
            {
                if (string.IsNullOrWhiteSpace(targetUserId))
                {
                    ModelState.AddModelError("", "No user was selected.");
                }
                else
                {
                    var user = await _userManager.FindByIdAsync(targetUserId);
                    if (user == null)
                    {
                        ModelState.AddModelError("", "Selected user was not found.");
                    }
                    else
                    {
                        if (User.Identity?.Name != null &&
                            string.Equals(user.Email, User.Identity.Name, StringComparison.OrdinalIgnoreCase) &&
                            user.IsActive)
                        {
                            ModelState.AddModelError("", "You cannot deactivate your own currently signed-in account.");
                            return View(await BuildVM(vm));
                        }

                        user.IsActive = !user.IsActive;
                        var result = await _userManager.UpdateAsync(user);

                        if (!result.Succeeded)
                        {
                            foreach (var error in result.Errors)
                            {
                                ModelState.AddModelError("", error.Description);
                            }
                        }
                        else
                        {
                            TempData["Success"] = user.IsActive
                                ? "User account activated successfully."
                                : "User account deactivated successfully.";

                            return RedirectToAction(nameof(Index));
                        }
                    }
                }
            }

            return View(await BuildVM(vm));
        }

        private async Task<RoleManagementVM> BuildVM(RoleManagementVM? vm = null)
        {
            await EnsureRolesAsync();
            vm ??= new RoleManagementVM();

            var allUsers = _userManager.Users
                .OrderBy(u => u.Email)
                .ToList();

            var staffUsers = new List<ApplicationUser>();
            foreach (var user in allUsers)
            {
                if (!await _userManager.IsInRoleAsync(user, SystemRoles.Member))
                {
                    staffUsers.Add(user);
                }
            }

            var allowedRoles = new List<string>
            {
                SystemRoles.Staff,
                SystemRoles.Sales,
                SystemRoles.Finance,
                SystemRoles.Manager,
                SystemRoles.Admin
            };

            vm.UserList = new SelectList(staffUsers, "Id", "Email", vm.UserId);
            vm.RoleList = new SelectList(allowedRoles, vm.RoleName);

            vm.ExistingUsers = new List<RoleManagementRowVM>();

            foreach (var user in staffUsers)
            {
                var userRoles = await _userManager.GetRolesAsync(user);

                vm.ExistingUsers.Add(new RoleManagementRowVM
                {
                    UserId = user.Id,
                    Email = user.Email ?? "",
                    Roles = userRoles.OrderBy(r => r).ToList(),
                    IsActive = user.IsActive
                });
            }

            return vm;
        }

        private async Task EnsureRolesAsync()
        {
            foreach (var role in SystemRoles.All)
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    await _roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }
    }
}