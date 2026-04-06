using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.CustomControllers;
using NCC_MMS.Data;
using NCC_MMS.Models;
using NCC_MMS.Utilities;
using NCC_MMS.ViewModels;
using System.Text;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "StaffOnly")]
    public class DiscountController : ElephantController
    {
        private readonly ChamberContext _context;

        public DiscountController(ChamberContext context)
        {
            _context = context;
        }

        private string ControllerName() =>
            ControllerContext.RouteData.Values["controller"]?.ToString() ?? "Discount";

        private async Task<int> GetActiveStatusIdAsync()
        {
            return await _context.MembershipStatuses
                .Where(s => s.Name == "Active")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();
        }

        private async Task<bool> IsActiveMemberAsync(int memberId)
        {
            int activeStatusId = await GetActiveStatusIdAsync();

            return await _context.Members
                .AnyAsync(m => m.ID == memberId && m.MembershipStatusID == activeStatusId);
        }

        private async Task<SelectList> BuildMemberSelectListAsync(object? selectedValue = null)
        {
            int activeStatusId = await GetActiveStatusIdAsync();

            int? selectedId = null;
            if (selectedValue is int intValue)
            {
                selectedId = intValue;
            }

            var members = await _context.Members
                .Where(m => m.MembershipStatusID == activeStatusId ||
                            (selectedId.HasValue && m.ID == selectedId.Value))
                .OrderBy(m => m.BusinessName)
                .AsNoTracking()
                .ToListAsync();

            return new SelectList(members, "ID", "BusinessName", selectedValue);
        }

        private IQueryable<DiscountOffer> BuildDiscountQuery(
            string? SearchString,
            int? memberID,
            DateTime? startFrom,
            DateTime? startTo,
            bool? activeOnly)
        {
            var offersQ = _context.DiscountOffers
                .Include(d => d.OfferingMember)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchString))
            {
                string ss = SearchString.Trim().ToUpper();
                offersQ = offersQ.Where(d =>
                    d.Title.ToUpper().Contains(ss) ||
                    d.Description.ToUpper().Contains(ss) ||
                    (d.PromoCode != null && d.PromoCode.ToUpper().Contains(ss)) ||
                    (d.OfferingMember != null && d.OfferingMember.BusinessName.ToUpper().Contains(ss)));
            }

            if (memberID.HasValue)
            {
                offersQ = offersQ.Where(d => d.OfferingMemberID == memberID.Value);
            }

            if (startFrom.HasValue)
            {
                offersQ = offersQ.Where(d => d.StartDate >= startFrom.Value);
            }

            if (startTo.HasValue)
            {
                offersQ = offersQ.Where(d => d.StartDate <= startTo.Value);
            }

            if (activeOnly == true)
            {
                offersQ = offersQ.Where(d => d.IsActive);
            }

            return offersQ;
        }

        public async Task<IActionResult> Index(
            string? SearchString,
            int? memberID,
            DateTime? startFrom,
            DateTime? startTo,
            bool? activeOnly,
            string? actionButton,
            int? page,
            int? pageSizeID,
            string sortDirection = "asc",
            string sortField = "Member")
        {
            string[] sortOptions = new[] { "Title", "Member", "Start", "End", "Active" };

            ViewData["Filtering"] = "btn-outline-secondary";
            int numberFilters = 0;

            var members = await _context.Members
                .OrderBy(m => m.BusinessName)
                .AsNoTracking()
                .ToListAsync();
            ViewData["MemberList"] = new SelectList(members, "ID", "BusinessName", memberID);

            var offersQ = BuildDiscountQuery(SearchString, memberID, startFrom, startTo, activeOnly);

            if (!string.IsNullOrWhiteSpace(SearchString)) numberFilters++;
            if (memberID.HasValue) numberFilters++;
            if (startFrom.HasValue) numberFilters++;
            if (startTo.HasValue) numberFilters++;
            if (activeOnly == true) numberFilters++;

            if (numberFilters != 0)
            {
                ViewData["Filtering"] = "btn-danger";
                ViewData["ShowFilter"] = "show";
            }

            ViewData["numberFilters"] = numberFilters;
            ViewData["SearchString"] = SearchString;
            ViewData["startFrom"] = startFrom?.ToString("yyyy-MM-dd");
            ViewData["startTo"] = startTo?.ToString("yyyy-MM-dd");
            ViewData["activeOnly"] = activeOnly == true;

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

            if (sortField == "Member")
            {
                offersQ = sortDirection == "asc"
                    ? offersQ.OrderBy(d => d.OfferingMember!.BusinessName).ThenBy(d => d.Title)
                    : offersQ.OrderByDescending(d => d.OfferingMember!.BusinessName).ThenBy(d => d.Title);
            }
            else if (sortField == "Start")
            {
                offersQ = sortDirection == "asc"
                    ? offersQ.OrderBy(d => d.StartDate).ThenBy(d => d.Title)
                    : offersQ.OrderByDescending(d => d.StartDate).ThenBy(d => d.Title);
            }
            else if (sortField == "End")
            {
                offersQ = sortDirection == "asc"
                    ? offersQ.OrderBy(d => d.EndDate).ThenBy(d => d.Title)
                    : offersQ.OrderByDescending(d => d.EndDate).ThenBy(d => d.Title);
            }
            else if (sortField == "Active")
            {
                offersQ = sortDirection == "asc"
                    ? offersQ.OrderBy(d => d.IsActive).ThenBy(d => d.Title)
                    : offersQ.OrderByDescending(d => d.IsActive).ThenBy(d => d.Title);
            }
            else
            {
                offersQ = sortDirection == "asc"
                    ? offersQ.OrderBy(d => d.Title).ThenBy(d => d.OfferingMember!.BusinessName)
                    : offersQ.OrderByDescending(d => d.Title).ThenBy(d => d.OfferingMember!.BusinessName);
            }

            ViewData["sortField"] = sortField;
            ViewData["sortDirection"] = sortDirection;

            int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
            ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);

            var pagedData = await PaginatedList<DiscountOffer>.CreateAsync(offersQ, page ?? 1, pageSize);
            return View(pagedData);
        }

        public async Task<IActionResult> Details(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            var offer = await _context.DiscountOffers
                .Include(d => d.OfferingMember)
                    .ThenInclude(m => m!.Contacts)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.ID == id);

            if (offer == null) return NotFound();

            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(offer);
        }

        [Authorize(Roles = "Admin,Sales,Manager")]
        public async Task<IActionResult> Create(int? memberId, string? returnURL)
        {
            if (memberId.HasValue)
            {
                bool isActiveMember = await IsActiveMemberAsync(memberId.Value);
                if (!isActiveMember)
                {
                    TempData["Error"] = "Discounts can only be created for active members.";

                    return RedirectToAction("Details", "Member", new
                    {
                        id = memberId.Value,
                        returnURL = returnURL
                    });
                }
            }

            ViewData["MemberList"] = await BuildMemberSelectListAsync(memberId);
            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;

            var vm = new DiscountOfferEditVM
            {
                OfferingMemberID = memberId ?? 0,
                StartDate = DateTime.Today,
                IsActive = true
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DiscountOfferEditVM vm, string? returnURL)
        {
            ViewData["MemberList"] = await BuildMemberSelectListAsync(vm.OfferingMemberID);
            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;

            if (!ModelState.IsValid)
                return View(vm);

            bool isActiveMember = await IsActiveMemberAsync(vm.OfferingMemberID);
            if (!isActiveMember)
            {
                ModelState.AddModelError(nameof(vm.OfferingMemberID), "Only active members can be selected for a discount.");
                TempData["Error"] = "Discount creation is limited to active members.";
                return View(vm);
            }

            try
            {
                var duplicateExists = await _context.DiscountOffers.AnyAsync(d =>
                    d.OfferingMemberID == vm.OfferingMemberID &&
                    d.Title.ToUpper() == vm.Title.Trim().ToUpper() &&
                    d.StartDate.Date == vm.StartDate.Date);

                if (duplicateExists)
                {
                    ModelState.AddModelError(string.Empty,
                        "A similar discount already exists for this member with the same title and start date.");
                    TempData["Error"] = "Duplicate discount detected.";
                    return View(vm);
                }

                var offer = new DiscountOffer
                {
                    OfferingMemberID = vm.OfferingMemberID,
                    Title = vm.Title.Trim(),
                    Description = vm.Description.Trim(),
                    PromoCode = string.IsNullOrWhiteSpace(vm.PromoCode) ? null : vm.PromoCode.Trim(),
                    StartDate = vm.StartDate,
                    EndDate = vm.EndDate,
                    IsActive = vm.IsActive,
                    Terms = string.IsNullOrWhiteSpace(vm.Terms) ? null : vm.Terms.Trim(),
                    RedemptionUrl = string.IsNullOrWhiteSpace(vm.RedemptionUrl) ? null : vm.RedemptionUrl.Trim()
                };

                _context.DiscountOffers.Add(offer);

                var providerMember = await _context.Members
                    .FirstOrDefaultAsync(m => m.ID == vm.OfferingMemberID);

                if (providerMember != null)
                {
                    providerMember.IsDiscountParticipant = true;
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Discount offer created successfully.";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
            catch
            {
                TempData["Error"] = "Unable to save the discount right now. Please review the information and try again.";
                return View(vm);
            }
        }

        [Authorize(Roles = "Admin,Sales,Manager")]
        public async Task<IActionResult> Edit(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            var offer = await _context.DiscountOffers
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.ID == id);

            if (offer == null) return NotFound();

            ViewData["MemberList"] = await BuildMemberSelectListAsync(offer.OfferingMemberID);
            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;

            var vm = new DiscountOfferEditVM
            {
                ID = offer.ID,
                RowVersion = offer.RowVersion,
                OfferingMemberID = offer.OfferingMemberID,
                Title = offer.Title,
                Description = offer.Description,
                PromoCode = offer.PromoCode,
                StartDate = offer.StartDate,
                EndDate = offer.EndDate,
                IsActive = offer.IsActive,
                Terms = offer.Terms,
                RedemptionUrl = offer.RedemptionUrl
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, DiscountOfferEditVM vm, string? returnURL)
        {
            if (id != vm.ID) return NotFound();

            ViewData["MemberList"] = await BuildMemberSelectListAsync(vm.OfferingMemberID);
            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;

            if (!ModelState.IsValid)
                return View(vm);

            var offer = await _context.DiscountOffers
                .FirstOrDefaultAsync(d => d.ID == id);

            if (offer == null) return NotFound();

            bool memberChanged = offer.OfferingMemberID != vm.OfferingMemberID;

            if (memberChanged)
            {
                bool isActiveMember = await IsActiveMemberAsync(vm.OfferingMemberID);
                if (!isActiveMember)
                {
                    ModelState.AddModelError(nameof(vm.OfferingMemberID), "Only active members can be selected for a discount.");
                    TempData["Error"] = "You can only reassign a discount to an active member.";
                    return View(vm);
                }
            }

            try
            {
                var duplicateExists = await _context.DiscountOffers.AnyAsync(d =>
                    d.ID != vm.ID &&
                    d.OfferingMemberID == vm.OfferingMemberID &&
                    d.Title.ToUpper() == vm.Title.Trim().ToUpper() &&
                    d.StartDate.Date == vm.StartDate.Date);

                if (duplicateExists)
                {
                    ModelState.AddModelError(string.Empty,
                        "A similar discount already exists for this member with the same title and start date.");
                    TempData["Error"] = "Duplicate discount detected.";
                    return View(vm);
                }

                _context.Entry(offer).Property("RowVersion").OriginalValue = vm.RowVersion;

                offer.OfferingMemberID = vm.OfferingMemberID;
                offer.Title = vm.Title.Trim();
                offer.Description = vm.Description.Trim();
                offer.PromoCode = string.IsNullOrWhiteSpace(vm.PromoCode) ? null : vm.PromoCode.Trim();
                offer.StartDate = vm.StartDate;
                offer.EndDate = vm.EndDate;
                offer.IsActive = vm.IsActive;
                offer.Terms = string.IsNullOrWhiteSpace(vm.Terms) ? null : vm.Terms.Trim();
                offer.RedemptionUrl = string.IsNullOrWhiteSpace(vm.RedemptionUrl) ? null : vm.RedemptionUrl.Trim();

                var providerMember = await _context.Members
                    .FirstOrDefaultAsync(m => m.ID == vm.OfferingMemberID);

                if (providerMember != null)
                {
                    providerMember.IsDiscountParticipant = true;
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Discount offer updated successfully.";
                return Redirect(returnURL ?? Url.Action(nameof(Details), new { id = offer.ID })!);
            }
            catch (DbUpdateConcurrencyException)
            {
                var databaseEntry = await _context.DiscountOffers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.ID == vm.ID);

                if (databaseEntry == null)
                {
                    ModelState.AddModelError(string.Empty, "This discount offer was deleted by another user.");
                }
                else
                {
                    vm.RowVersion = databaseEntry.RowVersion;
                    ModelState.Remove(nameof(vm.RowVersion));
                    ModelState.AddModelError(string.Empty,
                        "This discount offer was changed by another user after you opened it. Review the current values and save again.");
                }

                ViewData["MemberList"] = await BuildMemberSelectListAsync(vm.OfferingMemberID);
                TempData["Error"] = "Another user updated this discount offer. Please review and save again.";
                return View(vm);
            }
            catch
            {
                TempData["Error"] = "Unable to save the discount right now. Please review the information and try again.";
                return View(vm);
            }
        }

        [Authorize(Roles = "Admin,Sales,Manager")]
        public async Task<IActionResult> Delete(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            var offer = await _context.DiscountOffers
                .Include(d => d.OfferingMember)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.ID == id);

            if (offer == null) return NotFound();

            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(offer);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, string? returnURL)
        {
            var offer = await _context.DiscountOffers.FindAsync(id);
            if (offer == null)
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);

            try
            {
                _context.DiscountOffers.Remove(offer);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Discount offer deleted.";
            }
            catch
            {
                TempData["Error"] = "This discount could not be deleted right now.";
            }

            return Redirect(returnURL ?? Url.Action(nameof(Index))!);
        }

        public async Task<IActionResult> DownloadDiscountCsv(
            string? SearchString,
            int? memberID,
            DateTime? startFrom,
            DateTime? startTo,
            bool? activeOnly)
        {
            var offers = await BuildDiscountQuery(SearchString, memberID, startFrom, startTo, activeOnly)
                .OrderBy(d => d.OfferingMember!.BusinessName)
                .ThenBy(d => d.Title)
                .ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine("OfferingMember,Title,Description,PromoCode,StartDate,EndDate,Status,Terms,RedemptionUrl");

            foreach (var d in offers)
            {
                builder.AppendLine(
                    $"{Escape(d.OfferingMember?.BusinessName)}," +
                    $"{Escape(d.Title)}," +
                    $"{Escape(d.Description)}," +
                    $"{Escape(d.PromoCode)}," +
                    $"{d.StartDate:yyyy-MM-dd}," +
                    $"{(d.EndDate.HasValue ? d.EndDate.Value.ToString("yyyy-MM-dd") : "")}," +
                    $"{Escape(d.IsActive ? "Active" : "Inactive")}," +
                    $"{Escape(d.Terms)}," +
                    $"{Escape(d.RedemptionUrl)}");
            }

            string fileName = activeOnly == true
                ? $"Active_Discounts_{DateTime.Now:yyyyMMdd}.csv"
                : $"Discount_Report_{DateTime.Now:yyyyMMdd}.csv";

            return File(Encoding.UTF8.GetBytes(builder.ToString()), "text/csv", fileName);
        }

        public async Task<IActionResult> DiscountReport(
            string? SearchString,
            int? memberID,
            DateTime? startFrom,
            DateTime? startTo,
            bool? activeOnly)
        {
            var offers = await BuildDiscountQuery(SearchString, memberID, startFrom, startTo, activeOnly)
                .OrderBy(d => d.OfferingMember!.BusinessName)
                .ThenBy(d => d.Title)
                .ToListAsync();

            ViewData["ReportTitle"] = activeOnly == true
                ? "Available Active Discounts Report"
                : "Discount Offers Report";

            ViewData["ReportGeneratedOn"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            return View("DiscountReport", offers);
        }

        private string Escape(string? text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }
    }
}