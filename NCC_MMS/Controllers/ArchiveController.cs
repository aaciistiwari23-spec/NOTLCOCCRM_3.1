using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.Models;
using NCC_MMS.Utilities;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "FinanceOrAdmin")]
    public class ArchiveController : Controller
    {
        private readonly ChamberContext _context;

        public ArchiveController(ChamberContext context)
        {
            _context = context;
        }

        private string ControllerName() => ControllerContext.RouteData.Values["controller"]?.ToString() ?? "Archive";

        private async Task<int> GetStatusId(string statusName)
        {
            return await _context.MembershipStatuses
                .Where(s => s.Name == statusName)
                .Select(s => s.ID)
                .FirstOrDefaultAsync();
        }

        private SelectList SelectMemberSubCategoryList(int? categoryID, int? selectedSubCategoryID)
        {
            var subs = _context.MembershipSubCategories
                .Where(s => !categoryID.HasValue || s.MembershipCategoryID == categoryID.Value)
                .OrderBy(s => s.Name)
                .AsNoTracking()
                .ToList();

            return new SelectList(subs, "ID", "Name", selectedSubCategoryID);
        }

        public async Task<IActionResult> Index(
            string? SearchString,
            string? city,
            int? categoryID,
            int? subCategoryID,
            DateTime? renewalFrom,
            DateTime? renewalTo,
            string? actionButton,
            int? page,
            int? pageSizeID,
            string sortDirection = "asc",
            string sortField = "Business")
        {
            string[] sortOptions = new[] { "Business", "City", "Renewal", "Contact", "Classifications" };

            int archivedId = await GetStatusId("Archived");

            var membersQ = _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.CancellationReason)
                .Include(m => m.Contacts)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc.MembershipCategory)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID == archivedId)
                .AsQueryable();

            ViewData["CityList"] = new SelectList(await _context.Members
                .Where(m => m.MembershipStatusID == archivedId)
                .Select(m => m.City)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync(), city);

            ViewData["CategoryList"] = new SelectList(await _context.MembershipCategories
                .OrderBy(c => c.Name)
                .AsNoTracking()
                .ToListAsync(), "ID", "Name", categoryID);

            ViewData["SubCategoryList"] = SelectMemberSubCategoryList(categoryID, subCategoryID);

            ViewData["SearchString"] = SearchString ?? "";
            ViewData["city"] = city ?? "";
            ViewData["categoryID"] = categoryID;
            ViewData["subCategoryID"] = subCategoryID;
            ViewData["renewalFrom"] = renewalFrom?.ToString("yyyy-MM-dd");
            ViewData["renewalTo"] = renewalTo?.ToString("yyyy-MM-dd");

            int numberFilters = 0;
            ViewData["Filtering"] = "btn-outline-secondary";

            if (!string.IsNullOrWhiteSpace(SearchString))
            {
                string ss = SearchString.Trim().ToUpper();
                membersQ = membersQ.Where(m => m.BusinessName.ToUpper().Contains(ss));
                numberFilters++;
            }

            if (!string.IsNullOrWhiteSpace(city))
            {
                membersQ = membersQ.Where(m => m.City == city);
                numberFilters++;
            }

            if (renewalFrom.HasValue)
            {
                membersQ = membersQ.Where(m => m.RenewalDate >= renewalFrom.Value);
                numberFilters++;
            }

            if (renewalTo.HasValue)
            {
                membersQ = membersQ.Where(m => m.RenewalDate <= renewalTo.Value);
                numberFilters++;
            }

            if (subCategoryID.HasValue)
            {
                membersQ = membersQ.Where(m => m.MemberClassifications.Any(mc => mc.MembershipSubCategoryID == subCategoryID.Value));
                numberFilters++;
            }
            else if (categoryID.HasValue)
            {
                membersQ = membersQ.Where(m => m.MemberClassifications.Any(mc => mc.MembershipSubCategory.MembershipCategoryID == categoryID.Value));
                numberFilters++;
            }

            if (numberFilters != 0)
            {
                ViewData["Filtering"] = "btn-danger";
                ViewData["ShowFilter"] = "show";
            }
            ViewData["numberFilters"] = numberFilters;

            if (!string.IsNullOrEmpty(actionButton))
            {
                page = 1;
                if (sortOptions.Contains(actionButton))
                {
                    if (actionButton == sortField)
                        sortDirection = sortDirection == "asc" ? "desc" : "asc";
                    sortField = actionButton;
                }
            }

            if (sortField == "City")
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.City).ThenBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.City).ThenBy(m => m.BusinessName);
            }
            else if (sortField == "Renewal")
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.RenewalDate).ThenBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.RenewalDate).ThenBy(m => m.BusinessName);
            }
            else if (sortField == "Contact")
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.Contacts.OrderBy(c => c.ID).Select(c => c.LastName).FirstOrDefault())
                             .ThenBy(m => m.Contacts.OrderBy(c => c.ID).Select(c => c.FirstName).FirstOrDefault())
                             .ThenBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.Contacts.OrderBy(c => c.ID).Select(c => c.LastName).FirstOrDefault())
                             .ThenByDescending(m => m.Contacts.OrderBy(c => c.ID).Select(c => c.FirstName).FirstOrDefault())
                             .ThenBy(m => m.BusinessName);
            }
            else if (sortField == "Classifications")
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.MemberClassifications
                                            .OrderBy(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                                            .ThenBy(mc => mc.MembershipSubCategory.Name)
                                            .Select(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                                            .FirstOrDefault())
                             .ThenBy(m => m.MemberClassifications
                                            .OrderBy(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                                            .ThenBy(mc => mc.MembershipSubCategory.Name)
                                            .Select(mc => mc.MembershipSubCategory.Name)
                                            .FirstOrDefault())
                             .ThenBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.MemberClassifications
                                            .OrderBy(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                                            .ThenBy(mc => mc.MembershipSubCategory.Name)
                                            .Select(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                                            .FirstOrDefault())
                             .ThenByDescending(m => m.MemberClassifications
                                            .OrderBy(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                                            .ThenBy(mc => mc.MembershipSubCategory.Name)
                                            .Select(mc => mc.MembershipSubCategory.Name)
                                            .FirstOrDefault())
                             .ThenBy(m => m.BusinessName);
            }
            else
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.BusinessName);
            }

            ViewData["sortField"] = sortField;
            ViewData["sortDirection"] = sortDirection;

            int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
            ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);

            var pagedData = await PaginatedList<Member>.CreateAsync(membersQ, page ?? 1, pageSize);
            return View(pagedData);
        }

        public async Task<IActionResult> Details(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            int archivedId = await GetStatusId("Archived");

            var member = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.CancellationReason)
                .Include(m => m.Contacts)
                .Include(m => m.Notes)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc.MembershipCategory)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null) return NotFound();

            if (member.MembershipStatusID != archivedId)
            {
                TempData["Error"] = "This member is not archived.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(member);
        }

        public async Task<IActionResult> Restore(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            int archivedId = await GetStatusId("Archived");

            var member = await _context.Members
                .Include(m => m.MembershipStatus)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null) return NotFound();

            if (member.MembershipStatusID != archivedId)
            {
                TempData["Error"] = "Restore blocked: this member is not archived.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(member);
        }

        [HttpPost, ActionName("Restore")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreConfirmed(int id, byte[]? rowVersion, string? returnURL)
        {
            int archivedId = await GetStatusId("Archived");
            int activeId = await GetStatusId("Active");

            var member = await _context.Members.FirstOrDefaultAsync(m => m.ID == id);
            if (member == null)
            {
                TempData["Error"] = "Restore failed: member not found.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            if (member.MembershipStatusID != archivedId)
            {
                TempData["Error"] = "Restore blocked: this member is not archived.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            try
            {
                _context.Entry(member).Property("RowVersion").OriginalValue = rowVersion;

                member.MembershipStatusID = activeId;
                member.LastUpdated = DateTime.Now;

                await _context.SaveChangesAsync();

                TempData["Success"] = $"Restored: {member.BusinessName}";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "Restore failed because this record was changed by another user. Reload and try again.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
            catch
            {
                TempData["Error"] = "Restore failed.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
        }

        public async Task<IActionResult> Delete(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            int archivedId = await GetStatusId("Archived");

            var member = await _context.Members
                .Include(m => m.MembershipStatus)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null) return NotFound();

            if (member.MembershipStatusID != archivedId)
            {
                TempData["Error"] = "Delete blocked: this member is not archived.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(member);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, byte[]? rowVersion, string? returnURL)
        {
            int archivedId = await GetStatusId("Archived");

            var member = await _context.Members
                .Include(m => m.Contacts)
                .Include(m => m.Notes)
                .Include(m => m.MemberClassifications)
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null)
            {
                TempData["Error"] = "Delete failed: member not found.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            if (member.MembershipStatusID != archivedId)
            {
                TempData["Error"] = "Delete blocked: this member is not archived.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            try
            {
                _context.Entry(member).Property("RowVersion").OriginalValue = rowVersion;

                _context.Members.Remove(member);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Deleted permanently: {member.BusinessName}";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "Delete failed because this record was changed by another user. Reload and try again.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
            catch
            {
                TempData["Error"] = "Delete failed. This may be blocked by related data rules.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bulk(string bulkAction, int[] selectedIds, string? returnURL)
        {
            if (selectedIds == null || selectedIds.Length == 0)
            {
                TempData["Error"] = "Please select at least one member.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }

            int archivedId = await GetStatusId("Archived");
            int activeId = await GetStatusId("Active");

            try
            {
                var members = await _context.Members
                    .Include(m => m.Contacts)
                    .Include(m => m.Notes)
                    .Include(m => m.MemberClassifications)
                    .Where(m => selectedIds.Contains(m.ID))
                    .ToListAsync();

                members = members.Where(m => m.MembershipStatusID == archivedId).ToList();

                if (!members.Any())
                {
                    TempData["Error"] = "None of the selected members are archived.";
                    return Redirect(returnURL ?? Url.Action(nameof(Index))!);
                }

                if (bulkAction == "Restore")
                {
                    foreach (var m in members)
                    {
                        m.MembershipStatusID = activeId;
                        m.LastUpdated = DateTime.Now;
                    }

                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Restored {members.Count} member(s).";
                    return Redirect(returnURL ?? Url.Action(nameof(Index))!);
                }

                if (bulkAction == "Delete")
                {
                    _context.Members.RemoveRange(members);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Deleted permanently {members.Count} member(s).";
                    return Redirect(returnURL ?? Url.Action(nameof(Index))!);
                }

                TempData["Error"] = "Please select a bulk action.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
            catch
            {
                TempData["Error"] = "Bulk action failed.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
        }
    }
}