using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.Models;
using NCC_MMS.ViewModels;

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

                    return new MemberUserMapRowVM
                    {
                        MemberID = m.ID,
                        BusinessName = m.BusinessName,
                        StatusName = m.MembershipStatus?.Name ?? "",
                        IdentityUserId = m.IdentityUserId,
                        IdentityUserEmail = linkedUser?.Email,
                        PortalAccessEnabled = m.PortalAccessEnabled
                    };
                })
                .OrderBy(x => x.BusinessName)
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

            string tempPassword = $"Welcome@{DateTime.Now.Year}!{Guid.NewGuid().ToString().Substring(0, 4)}";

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

                // UPDATED: Demo-friendly message providing credentials immediately
                TempData["Success"] = $"Account created! Login: {email} | Temp Password: {tempPassword} (Copy this now for the member).";
            }
            else
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                TempData["Error"] = $"Failed to create account: {errors}";
            }

            return RedirectToAction("Details", "Member", new { id = memberId });
        }
    }
}