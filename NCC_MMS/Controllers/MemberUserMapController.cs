using Humanizer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using NCC_MMS.Data;
using NCC_MMS.Models;
using NCC_MMS.ViewModels;
using System.IO;
using System.Reflection.Emit;
using System.Security.Cryptography;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class MemberUserMapController : Controller
    {
        private readonly ChamberContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MemberUserMapController(
            ChamberContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<MemberUserMapVM> BuildVM(MemberUserMapVM? vm = null)
        {
            vm ??= new MemberUserMapVM();

            var members = await _context.Members
                .Include(m => m.MembershipStatus)
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            var allUsers = await _userManager.Users
                .OrderBy(u => u.Email)
                .ToListAsync();

            var memberUsers = new List<ApplicationUser>();

            foreach (var user in allUsers)
            {
                if (await _userManager.IsInRoleAsync(user, SystemRoles.Member))
                {
                    memberUsers.Add(user);
                }
            }

            vm.MemberList = new SelectList(members, "ID", "BusinessName", vm.MemberID);
            vm.UserList = new SelectList(memberUsers, "Id", "Email", vm.IdentityUserId);

            vm.ExistingMappings = members
                .Select(m =>
                {
                    var linkedUser = memberUsers.FirstOrDefault(u => u.Id == m.IdentityUserId);
                    var requestingUser = memberUsers.FirstOrDefault(u => u.RequestedMemberID == m.ID);

                    return new MemberUserMapRowVM
                    {
                        MemberID = m.ID,
                        BusinessName = m.BusinessName,
                        StatusName = m.MembershipStatus?.Name ?? "",
                        IdentityUserId = m.IdentityUserId,
                        IdentityUserEmail = linkedUser?.Email,
                        PortalAccessEnabled = m.PortalAccessEnabled,
                        PendingRequestEmail = linkedUser == null ? requestingUser?.Email : null,
                        PendingRequestUserId = linkedUser == null ? requestingUser?.Id : null,
                        PendingRequestDate = linkedUser == null ? requestingUser?.CreatedOn : null
                    };
                })
                .OrderByDescending(x => x.PendingRequestEmail != null)
                .ThenBy(x => x.BusinessName)
                .ToList();

            return vm;
        }
        public async Task<IActionResult> Index()
        {
            return View(await BuildVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(MemberUserMapVM vm, string actionButton)
        {
            if (actionButton == "Save")
            {
                if (!vm.MemberID.HasValue)
                {
                    ModelState.AddModelError("", "Please select a member.");
                }

                if (string.IsNullOrWhiteSpace(vm.IdentityUserId))
                {
                    ModelState.AddModelError("", "Please select a member portal user.");
                }

                if (ModelState.IsValid)
                {
                    var member = await _context.Members.FirstOrDefaultAsync(m => m.ID == vm.MemberID.Value);
                    if (member == null)
                    {
                        ModelState.AddModelError("", "Selected member was not found.");
                    }
                    else
                    {
                        var selectedUser = await _userManager.FindByIdAsync(vm.IdentityUserId);
                        if (selectedUser == null)
                        {
                            ModelState.AddModelError("", "Selected portal user was not found.");
                        }
                        else if (!await _userManager.IsInRoleAsync(selectedUser, SystemRoles.Member))
                        {
                            ModelState.AddModelError("", "Only member portal users can be linked here.");
                        }
                        else
                        {
                            bool userAlreadyLinkedElsewhere = await _context.Members
                                .AnyAsync(m => m.ID != member.ID && m.IdentityUserId == vm.IdentityUserId);

                            if (userAlreadyLinkedElsewhere)
                            {
                                ModelState.AddModelError("", "That login is already linked to another member.");
                            }
                            else
                            {
                                member.IdentityUserId = vm.IdentityUserId;
                                member.PortalAccessEnabled = vm.PortalAccessEnabled;
                                member.LastUpdated = DateTime.Now;

                                _context.Update(member);
                                await _context.SaveChangesAsync();

                                // UPDATED: Clearer success message for manual mapping
                                TempData["Success"] = $"Portal access granted! Account linked to {selectedUser.Email}. Member can now log in.";
                                return RedirectToAction(nameof(Index));
                            }
                        }
                    }
                }
            }
            else if (actionButton == "Clear")
            {
                if (!vm.MemberID.HasValue)
                {
                    ModelState.AddModelError("", "Please select a member to clear.");
                }
                else
                {
                    var member = await _context.Members.FirstOrDefaultAsync(m => m.ID == vm.MemberID.Value);
                    if (member == null)
                    {
                        ModelState.AddModelError("", "Selected member was not found.");
                    }
                    else
                    {
                        member.IdentityUserId = null;
                        member.PortalAccessEnabled = false;
                        member.LastUpdated = DateTime.Now;

                        _context.Update(member);
                        await _context.SaveChangesAsync();

                        TempData["Success"] = "Member portal mapping cleared.";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }

            return View(await BuildVM(vm));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "SalesOrAdmin")]
        public async Task<IActionResult> GenerateMemberLogin(int memberId)
        {
            var member = await _context.Members
                .Include(m => m.Contacts)
                .FirstOrDefaultAsync(m => m.ID == memberId);

            if (member == null) return NotFound();

            var primaryContact = member.Contacts.OrderBy(c => c.ID).FirstOrDefault();
            if (primaryContact == null || string.IsNullOrWhiteSpace(primaryContact.Email))
            {
                TempData["Error"] = "Cannot generate login: The business has no primary contact email.";
                return RedirectToAction("Details", "Member", new { id = memberId });
            }

            var email = primaryContact.Email.Trim();

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                TempData["Error"] = $"An account with email {email} already exists. Please map it manually.";
                return RedirectToAction("Details", "Member", new { id = memberId });
            }

            static string GenerateTemporaryPassword(int length = 16)
            {
                const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
                const string lower = "abcdefghijklmnopqrstuvwxyz";
                const string digits = "0123456789";
                const string special = "!@$?_-.";
                var allChars = upper + lower + digits + special;

                if (length < 8)
                {
                    length = 8;
                }

                var passwordChars = new char[length];
                passwordChars[0] = upper[System.Security.Cryptography.RandomNumberGenerator.GetInt32(upper.Length)];
                passwordChars[1] = lower[System.Security.Cryptography.RandomNumberGenerator.GetInt32(lower.Length)];
                passwordChars[2] = digits[System.Security.Cryptography.RandomNumberGenerator.GetInt32(digits.Length)];
                passwordChars[3] = special[System.Security.Cryptography.RandomNumberGenerator.GetInt32(special.Length)];

                for (int i = 4; i < passwordChars.Length; i++)
                {
                    passwordChars[i] = allChars[System.Security.Cryptography.RandomNumberGenerator.GetInt32(allChars.Length)];
                }

                for (int i = passwordChars.Length - 1; i > 0; i--)
                {
                    int swapIndex = System.Security.Cryptography.RandomNumberGenerator.GetInt32(i + 1);
                    (passwordChars[i], passwordChars[swapIndex]) = (passwordChars[swapIndex], passwordChars[i]);
                }

                return new string(passwordChars);
            }

            string tempPassword = GenerateTemporaryPassword();

            var newUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = primaryContact.FirstName,
                LastName = primaryContact.LastName,
                IsActive = true,
                CreatedOn = DateTime.Now
            };

            var createResult = await _userManager.CreateAsync(newUser, tempPassword);

            if (createResult.Succeeded)
            {
                await _userManager.AddToRoleAsync(newUser, SystemRoles.Member);

                member.IdentityUserId = newUser.Id;
                member.PortalAccessEnabled = true;
                member.LastUpdated = DateTime.Now;

                _context.Update(member);
                await _context.SaveChangesAsync();


                 TempData["Success"] = $"Account created successfully for {email}. Share access details with the member through a secure channel.";
            }
            else
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                TempData["Error"] = $"Failed to create account: {errors}";
            }

            return RedirectToAction("Details", "Member", new { id = memberId });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveRequest(string userId, int memberId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                TempData["Error"] = "Invalid request.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(userId);
            var member = await _context.Members
                .Include(m => m.Contacts)
                .FirstOrDefaultAsync(m => m.ID == memberId);

            if (user == null || member == null)
            {
                TempData["Error"] = "User or member not found.";
                return RedirectToAction(nameof(Index));
            }

            var primaryContact = member.Contacts.OrderBy(c => c.ID).FirstOrDefault();
            var businessEmail = primaryContact?.Email?.Trim().ToLower();
            var registeredEmail = user.Email?.Trim().ToLower();

            if (string.IsNullOrWhiteSpace(businessEmail) || string.IsNullOrWhiteSpace(registeredEmail))
            {
                TempData["Error"] = "Cannot verify email match — business contact email or registered email is missing.";
                return RedirectToAction(nameof(Index));
            }

            if (businessEmail != registeredEmail)
            {
                TempData["Error"] = $"Email mismatch. The registered email '{user.Email}' does not match the business contact email '{primaryContact?.Email}'. Access denied.";
                return RedirectToAction(nameof(Index));
            }

            bool alreadyLinked = await _context.Members
                .AnyAsync(m => m.ID != memberId && m.IdentityUserId == userId);

            if (alreadyLinked)
            {
                TempData["Error"] = "This account is already linked to another member.";
                return RedirectToAction(nameof(Index));
            }

            member.IdentityUserId = userId;
            member.PortalAccessEnabled = true;
            member.LastUpdated = DateTime.Now;
            user.RequestedMemberID = null;

            _context.Update(member);
            await _userManager.UpdateAsync(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Portal access approved for {user.Email}. They can now log in to the member portal.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRequest(string userId, int memberId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                TempData["Error"] = "Invalid request.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(userId);
            var member = await _context.Members.FirstOrDefaultAsync(m => m.ID == memberId);

            if (user == null || member == null)
            {
                TempData["Error"] = "User or member not found.";
                return RedirectToAction(nameof(Index));
            }

            user.RequestedMemberID = null;
            user.IsActive = false;

            await _userManager.UpdateAsync(user);

            TempData["Success"] = $"Request from {user.Email} has been rejected and the account deactivated.";
            return RedirectToAction(nameof(Index));
        }

    }
}