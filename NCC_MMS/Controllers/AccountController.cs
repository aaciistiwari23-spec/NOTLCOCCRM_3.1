using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.Models;
using NCC_MMS.ViewModels;
using System.Text;

namespace NCC_MMS.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ChamberContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ChamberContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
        }

        [AllowAnonymous]
        public IActionResult MemberLogin()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MemberLogin(MemberLoginVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var user = await _userManager.FindByEmailAsync(vm.Email);
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError("", "Invalid login attempt.");
                return View(vm);
            }

            var result = await _signInManager.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Account locked due to multiple failed attempts. Try again in 15 minutes.");
                return View(vm);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Invalid login attempt.");
                return View(vm);
            }

            if (!await _userManager.IsInRoleAsync(user, SystemRoles.Member))
            {
                await _signInManager.SignOutAsync();
                ModelState.AddModelError("", "This account is not authorized for member access.");
                return View(vm);
            }

            return RedirectToAction("Launch", "MemberPortal");
        }

        [AllowAnonymous]
        public IActionResult StaffLogin()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffLogin(StaffLoginVM vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var user = await _userManager.FindByEmailAsync(vm.Email);
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError("", "Invalid login attempt.");
                return View(vm);
            }

            var result = await _signInManager.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Account locked due to multiple failed attempts. Try again in 15 minutes.");
                return View(vm);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Invalid login attempt.");
                return View(vm);
            }

            bool isAllowed = false;
            foreach (var role in SystemRoles.StaffRoles)
            {
                if (await _userManager.IsInRoleAsync(user, role))
                {
                    isAllowed = true;
                    break;
                }
            }

            if (!isAllowed)
            {
                await _signInManager.SignOutAsync();
                ModelState.AddModelError("", "This account is not authorized for staff access.");
                return View(vm);
            }

            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        public IActionResult MemberRegister()
        {
            var vm = new MemberRegisterVM
            {
                MemberList = new SelectList(
                    _context.Members
                        .Where(m => m.MembershipStatus.Name == "Active")
                        .OrderBy(m => m.BusinessName)
                        .Select(m => new { m.ID, m.BusinessName })
                        .ToList(),
                    "ID", "BusinessName")
            };
            return View(vm);
        }
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MemberRegister(MemberRegisterVM vm)
        {
            if (!ModelState.IsValid)
            {
                vm.MemberList = new SelectList(
                    _context.Members
                        .Where(m => m.MembershipStatus.Name == "Active")
                        .OrderBy(m => m.BusinessName)
                        .Select(m => new { m.ID, m.BusinessName })
                        .ToList(),
                    "ID", "BusinessName");
                return View(vm);
            }

            await EnsureRolesAsync();

            var existingUser = await _userManager.FindByEmailAsync(vm.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("", "An account with that email already exists.");
                vm.MemberList = new SelectList(
                    _context.Members
                        .Where(m => m.MembershipStatus.Name == "Active")
                        .OrderBy(m => m.BusinessName)
                        .Select(m => new { m.ID, m.BusinessName })
                        .ToList(),
                    "ID", "BusinessName");
                return View(vm);
            }

            var user = new ApplicationUser
            {
                UserName = vm.Email,
                Email = vm.Email,
                EmailConfirmed = true,
                IsActive = true,
                CreatedOn = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, vm.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, SystemRoles.Member);

                if (vm.MemberID.HasValue)
                {
                    user.RequestedMemberID = vm.MemberID.Value;
                    await _userManager.UpdateAsync(user);
                }

                TempData["Success"] = "Your account was created. Chamber staff will activate your portal access shortly.";
                return RedirectToAction(nameof(MemberLogin));
            }
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            vm.MemberList = new SelectList(
                _context.Members
                    .Where(m => m.MembershipStatus.Name == "Active")
                    .OrderBy(m => m.BusinessName)
                    .Select(m => new { m.ID, m.BusinessName })
                    .ToList(),
                "ID", "BusinessName");

            return View(vm);
        }

        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> StaffCreate()
        {
            var vm = new StaffCreateVM();
            await PopulateStaffRoleList(vm);
            return View(vm);
        }

        [HttpPost]
        [Authorize(Policy = "AdminOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffCreate(StaffCreateVM vm)
        {
            await PopulateStaffRoleList(vm);

            if (!ModelState.IsValid)
                return View(vm);

            await EnsureRolesAsync();

            var user = new ApplicationUser
            {
                UserName = vm.Email,
                Email = vm.Email,
                EmailConfirmed = true,
                FirstName = vm.FirstName,
                LastName = vm.LastName,
                IsActive = true,
                CreatedOn = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, vm.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, vm.SelectedRole);
                TempData["Success"] = "Staff account created successfully.";
                return RedirectToAction("Index", "RoleManagement");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(vm);
        }

        [Authorize(Policy = "StaffOnly")]
        public async Task<IActionResult> StaffProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(StaffLogin));
            }

            var roles = await _userManager.GetRolesAsync(user);

            var vm = new StaffProfileVM
            {
                Email = user.Email ?? "",
                FirstName = user.FirstName,
                LastName = user.LastName,
                CurrentRolesText = roles.Any() ? string.Join(", ", roles.OrderBy(r => r)) : "No roles assigned"
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize(Policy = "StaffOnly")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffProfile(StaffProfileVM vm)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(StaffLogin));
            }

            var roles = await _userManager.GetRolesAsync(user);
            vm.CurrentRolesText = roles.Any() ? string.Join(", ", roles.OrderBy(r => r)) : "No roles assigned";

            if (!ModelState.IsValid)
                return View(vm);

            bool changedAnything = false;

            if (!string.Equals(user.Email, vm.Email, StringComparison.OrdinalIgnoreCase))
            {
                var existingUser = await _userManager.FindByEmailAsync(vm.Email);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    ModelState.AddModelError("", "That email is already in use by another account.");
                    return View(vm);
                }

                user.Email = vm.Email;
                user.UserName = vm.Email;
                changedAnything = true;
            }

            if (user.FirstName != vm.FirstName)
            {
                user.FirstName = vm.FirstName;
                changedAnything = true;
            }

            if (user.LastName != vm.LastName)
            {
                user.LastName = vm.LastName;
                changedAnything = true;
            }

            if (changedAnything)
            {
                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError("", error.Description);
                    }
                    return View(vm);
                }
            }

            if (!string.IsNullOrWhiteSpace(vm.NewPassword))
            {
                string resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                var passwordResult = await _userManager.ResetPasswordAsync(user, resetToken, vm.NewPassword);

                if (!passwordResult.Succeeded)
                {
                    foreach (var error in passwordResult.Errors)
                    {
                        ModelState.AddModelError("", error.Description);
                    }
                    return View(vm);
                }

                changedAnything = true;
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = changedAnything
                ? "Your staff profile was updated successfully."
                : "No changes were made.";

            return RedirectToAction(nameof(StaffProfile));
        }

        [AllowAnonymous]
        public IActionResult ForgotPassword(string userType = "staff")
        {
            return View(new ForgotPasswordVM
            {
                UserType = string.Equals(userType, "member", StringComparison.OrdinalIgnoreCase) ? "member" : "staff"
            });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVM vm)
        {
            vm.UserType = string.Equals(vm.UserType, "member", StringComparison.OrdinalIgnoreCase) ? "member" : "staff";

            if (!ModelState.IsValid)
                return View(vm);

            var confirmationVM = new ForgotPasswordConfirmationVM
            {
                UserType = vm.UserType
            };

            var user = await _userManager.FindByEmailAsync(vm.Email);

            if (user != null && user.IsActive)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                confirmationVM.ResetLink = Url.Action(
                    nameof(ResetPassword),
                    "Account",
                    new
                    {
                        email = user.Email,
                        token = encodedToken,
                        userType = vm.UserType
                    },
                    protocol: Request.Scheme);
            }

            return View("ForgotPasswordConfirmation", confirmationVM);
        }

        [AllowAnonymous]
        public IActionResult ResetPassword(string? email, string? token, string userType = "staff")
        {
            userType = string.Equals(userType, "member", StringComparison.OrdinalIgnoreCase) ? "member" : "staff";

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "Invalid password reset request.";
                return RedirectToAction(nameof(ForgotPassword), new { userType });
            }

            var vm = new ResetPasswordVM
            {
                Email = email,
                Token = token,
                UserType = userType
            };

            return View(vm);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM vm)
        {
            vm.UserType = string.Equals(vm.UserType, "member", StringComparison.OrdinalIgnoreCase) ? "member" : "staff";

            if (!ModelState.IsValid)
                return View(vm);

            var user = await _userManager.FindByEmailAsync(vm.Email);
            if (user == null || !user.IsActive)
            {
                TempData["Success"] = "Password reset completed.";
                return RedirectToAction(vm.UserType == "member" ? nameof(MemberLogin) : nameof(StaffLogin));
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(vm.Token));
            }
            catch
            {
                ModelState.AddModelError("", "Invalid or corrupted reset token.");
                return View(vm);
            }

            var result = await _userManager.ResetPasswordAsync(user, decodedToken, vm.Password);

            if (result.Succeeded)
            {
                TempData["Success"] = "Password reset successful. You can now log in.";
                return RedirectToAction(vm.UserType == "member" ? nameof(MemberLogin) : nameof(StaffLogin));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MemberLogout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(MemberLogin));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffLogout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(StaffLogin));
        }

        public IActionResult AccessDenied()
        {
            if (User.Identity?.IsAuthenticated == true &&
                SystemRoles.StaffRoles.Any(r => User.IsInRole(r)))
            {
                TempData["Error"] = "You do not have permission to access that page.";
                return RedirectToAction("Index", "Home");
            }

            return RedirectToAction(nameof(StaffLogin));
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

        private async Task PopulateStaffRoleList(StaffCreateVM vm)
        {
            await EnsureRolesAsync();

            var allowedRoles = new List<string>
            {
                SystemRoles.Staff,
                SystemRoles.Sales,
                SystemRoles.Finance,
                SystemRoles.Manager,
                SystemRoles.Admin
            };

            vm.RoleList = new SelectList(allowedRoles, vm.SelectedRole);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult GetBusinessEmail(int memberId)
        {
            var member = _context.Members
                .Include(m => m.Contacts)
                .FirstOrDefault(m => m.ID == memberId);

            if (member == null)
                return Json(new { email = "", found = false });

            var email = member.Contacts
                .OrderBy(c => c.ID)
                .Select(c => c.Email)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(email))
                return Json(new { email = "", found = false });

            return Json(new { email = email, found = true });
        }
    }
}