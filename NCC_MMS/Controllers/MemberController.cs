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
    public class MemberController : ElephantController
    {
        private readonly ChamberContext _context;

        public MemberController(ChamberContext context)
        {
            _context = context;
        }

        #region Helpers
        private SelectList GetProvincesList(string? selectedProvince = null)
        {
            var provinces = new List<string>
            {
                "Alberta", "British Columbia", "Manitoba", "New Brunswick",
                "Newfoundland and Labrador", "Northwest Territories", "Nova Scotia",
                "Nunavut", "Ontario", "Prince Edward Island", "Quebec",
                "Saskatchewan", "Yukon"
            };
            return new SelectList(provinces, selectedProvince);
        }

        private async Task<double> CalculateAnnualFeeAsync(int membershipTypeID, int employeeCount)
        {
            var membershipTypeName = await _context.MembershipTypes
                .Where(mt => mt.ID == membershipTypeID)
                .Select(mt => mt.Name)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(membershipTypeName))
                return 0;

            return membershipTypeName switch
            {
                "Associate" => 75,
                "Not For Profit" => 250,
                "Standard Business" when employeeCount >= 1 && employeeCount <= 3 => 350,
                "Standard Business" when employeeCount >= 4 && employeeCount <= 10 => 400,
                "Standard Business" when employeeCount >= 11 && employeeCount <= 20 => 475,
                "Standard Business" when employeeCount >= 21 && employeeCount <= 35 => 520,
                "Standard Business" when employeeCount > 35 => 650,
                _ => 0
            };
        }

        private void PopulateAssignedSubCategoryData(Member member)
        {
            var allSubCats = _context.MembershipSubCategories
                .Include(s => s.MembershipCategory)
                .OrderBy(s => s.MembershipCategory!.Name)
                .ThenBy(s => s.Name)
                .ToList();

            var currentMemberSubCats = new HashSet<int>(
                member.MemberClassifications.Select(c => c.MembershipSubCategoryID));

            var viewModel = new List<CheckBoxVM>();

            foreach (var subCat in allSubCats)
            {
                viewModel.Add(new CheckBoxVM
                {
                    ID = subCat.ID,
                    Name = subCat.Name,
                    CategoryName = subCat.MembershipCategory?.Name ?? "Uncategorized",
                    CategoryID = subCat.MembershipCategoryID,
                    IsChecked = currentMemberSubCats.Contains(subCat.ID)
                });
            }

            ViewData["SubCategoryOptions"] = viewModel;
            ViewBag.SubCategoryOptions = viewModel;
        }

        private async Task PopulateCancellationReasonList(int? selectedId = null)
        {
            var reasons = await _context.CancellationReasons
                .OrderBy(r => r.Reason)
                .AsNoTracking()
                .ToListAsync();

            ViewData["CancellationReasonID"] = new SelectList(reasons, "ID", "Reason", selectedId);
        }

        private string ControllerName() =>
            ControllerContext.RouteData.Values["controller"]?.ToString() ?? "Member";

        private async Task<int> GetStatusId(string statusName)
        {
            return await _context.MembershipStatuses
                .Where(s => s.Name == statusName)
                .Select(s => s.ID)
                .FirstOrDefaultAsync();
        }

        private bool CanArchive(Member m, int expiredStatusId, int cancelledStatusId)
        {
            return m.MembershipStatusID == expiredStatusId || m.MembershipStatusID == cancelledStatusId;
        }

        private IQueryable<Member> BuildMembersQuery(
            string? SearchString,
            int? statusID,
            string? city,
            int? categoryID,
            int? subCategoryID,
            DateTime? renewalFrom,
            DateTime? renewalTo)
        {
            int archivedStatusID = _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefault();

            var membersQ = _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.Contacts)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc!.MembershipCategory)
                .AsNoTracking()
                .AsQueryable();

            if (archivedStatusID != 0)
            {
                membersQ = membersQ.Where(m => m.MembershipStatusID != archivedStatusID);
            }

            if (statusID.HasValue)
            {
                membersQ = membersQ.Where(m => m.MembershipStatusID == statusID.Value);
            }

            if (!string.IsNullOrWhiteSpace(SearchString))
            {
                string ss = SearchString.Trim().ToUpper();
                membersQ = membersQ.Where(m => m.BusinessName.ToUpper().Contains(ss));
            }

            if (!string.IsNullOrWhiteSpace(city))
            {
                membersQ = membersQ.Where(m => m.City == city);
            }

            if (renewalFrom.HasValue)
            {
                membersQ = membersQ.Where(m => m.RenewalDate >= renewalFrom.Value);
            }

            if (renewalTo.HasValue)
            {
                membersQ = membersQ.Where(m => m.RenewalDate <= renewalTo.Value);
            }

            if (subCategoryID.HasValue)
            {
                membersQ = membersQ.Where(m =>
                    m.MemberClassifications.Any(mc => mc.MembershipSubCategoryID == subCategoryID.Value));
            }
            else if (categoryID.HasValue)
            {
                membersQ = membersQ.Where(m =>
                    m.MemberClassifications.Any(mc => mc.MembershipSubCategory!.MembershipCategoryID == categoryID.Value));
            }

            return membersQ;
        }

        private async Task<bool> BusinessNameExistsAsync(string businessName, int? ignoreId = null)
        {
            businessName = businessName.Trim().ToUpper();

            return await _context.Members.AnyAsync(m =>
                m.BusinessName.ToUpper() == businessName &&
                (!ignoreId.HasValue || m.ID != ignoreId.Value));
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

        private string GetFullCsvHeader()
        {
            return "BusinessName,FirstName,LastName,Email,Phone,Extension,JobTitle,Address,City,Province,PostalCode,Employees,MembershipType,Fee,Renewal,Status,DiscountProgram,Joined,Website,LinkedIn,Instagram,Facebook,Category,Subcategory";
        }

        private string GenerateFullCsvRow(Member m)
        {
            var p = m.Contacts?.OrderBy(c => c.ID).FirstOrDefault();

            var categoryNames = m.MemberClassifications?
                .Where(mc => mc.MembershipSubCategory?.MembershipCategory != null)
                .Select(mc => mc.MembershipSubCategory!.MembershipCategory!.Name.Trim())
                .Distinct()
                .OrderBy(n => n)
                .ToList() ?? new List<string>();

            var subCategoryNames = m.MemberClassifications?
                .Where(mc => mc.MembershipSubCategory != null)
                .Select(mc => mc.MembershipSubCategory!.Name.Trim())
                .Distinct()
                .OrderBy(n => n)
                .ToList() ?? new List<string>();

            string categories = string.Join(", ", categoryNames);
            string subCategories = string.Join(", ", subCategoryNames);

            return $"{Escape(m.BusinessName)},{Escape(p?.FirstName)},{Escape(p?.LastName)},{Escape(p?.Email)},{Escape(p?.Phone)},{Escape(p?.Extension)},{Escape(p?.JobTitle)},{Escape(m.StreetAddress)},{Escape(m.City)},{Escape(m.Province)},{Escape(m.PostalCode)},{m.EmployeeCount},{Escape(m.MembershipType?.Name)},{m.AnnualFee},{m.RenewalDate:yyyy-MM-dd},{Escape(m.MembershipStatus?.Name)},{m.IsDiscountParticipant},{m.DateJoined:yyyy-MM-dd},{Escape(m.WebsiteUrl)},{Escape(m.LinkedInUrl)},{Escape(m.InstagramUrl)},{Escape(m.FacebookUrl)},{Escape(categories)},{Escape(subCategories)}";
        }

        private string Escape(string? text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }
        #endregion

        [HttpGet]
        public async Task<JsonResult> GetSubCategories(int? categoryID)
        {
            var subCategories = await _context.MembershipSubCategories
                .Where(s => !categoryID.HasValue || s.MembershipCategoryID == categoryID.Value)
                .OrderBy(s => s.Name)
                .Select(s => new
                {
                    id = s.ID,
                    name = s.Name
                })
                .ToListAsync();

            return Json(subCategories);
        }

        public async Task<IActionResult> Index(
            string? SearchString,
            int? statusID,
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
            string[] sortOptions = new[] { "Business", "City", "Renewal", "Status", "Contact", "Category" };

            ViewData["Filtering"] = "btn-outline-secondary";
            int numberFilters = 0;

            var statuses = await _context.MembershipStatuses
                .Where(s => s.Name != "Archived")
                .OrderBy(s => s.Name)
                .ToListAsync();
            ViewData["statusID"] = new SelectList(statuses, "ID", "Name", statusID);

            int expiredStatusID = await GetStatusId("Expired");
            int cancelledStatusID = await GetStatusId("Cancelled");

            var membersQ = BuildMembersQuery(
                SearchString,
                statusID,
                city,
                categoryID,
                subCategoryID,
                renewalFrom,
                renewalTo);

            ViewData["CityList"] = new SelectList(await _context.Members
                .Select(m => m.City)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync(), city);

            ViewData["CategoryList"] = new SelectList(await _context.MembershipCategories
                .OrderBy(c => c.Name)
                .ToListAsync(), "ID", "Name", categoryID);

            ViewData["SubCategoryList"] = SelectMemberSubCategoryList(categoryID, subCategoryID);
            ViewData["renewalFrom"] = renewalFrom?.ToString("yyyy-MM-dd");
            ViewData["renewalTo"] = renewalTo?.ToString("yyyy-MM-dd");

            if (statusID.HasValue) numberFilters++;
            if (!string.IsNullOrWhiteSpace(SearchString)) numberFilters++;
            if (!string.IsNullOrWhiteSpace(city)) numberFilters++;
            if (renewalFrom.HasValue) numberFilters++;
            if (renewalTo.HasValue) numberFilters++;
            if (subCategoryID.HasValue) numberFilters++;
            else if (categoryID.HasValue) numberFilters++;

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
            else if (sortField == "Status")
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.MembershipStatus!.Name).ThenBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.MembershipStatus!.Name).ThenBy(m => m.BusinessName);
            }
            else if (sortField == "Contact")
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.Contacts.OrderBy(c => c.ID).Select(c => c.LastName).FirstOrDefault())
                              .ThenBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.Contacts.OrderBy(c => c.ID).Select(c => c.LastName).FirstOrDefault())
                              .ThenBy(m => m.BusinessName);
            }
            else if (sortField == "Category")
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.MemberClassifications
                        .OrderBy(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                        .Select(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                        .FirstOrDefault()).ThenBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.MemberClassifications
                        .OrderBy(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                        .Select(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                        .FirstOrDefault()).ThenBy(m => m.BusinessName);
            }
            else
            {
                membersQ = sortDirection == "asc"
                    ? membersQ.OrderBy(m => m.BusinessName)
                    : membersQ.OrderByDescending(m => m.BusinessName);
            }

            ViewData["sortField"] = sortField;
            ViewData["sortDirection"] = sortDirection;
            ViewData["SearchString"] = SearchString;

            int pageSize = PageSizeHelper.SetPageSize(HttpContext, pageSizeID, ControllerName());
            ViewData["pageSizeID"] = PageSizeHelper.PageSizeList(pageSize);

            var pagedData = await PaginatedList<Member>.CreateAsync(membersQ, page ?? 1, pageSize);

            ViewData["CanArchiveMap"] = pagedData.ToDictionary(m => m.ID, m => CanArchive(m, expiredStatusID, cancelledStatusID));

            return View(pagedData);
        }

        public async Task<IActionResult> Details(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            var member = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.CancellationReason)
                .Include(m => m.Contacts)
                .Include(m => m.Notes)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc!.MembershipCategory)
                .Include(m => m.DiscountOffers)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null) return NotFound();

            ViewData["ExpiredStatusID"] = await GetStatusId("Expired");
            ViewData["CancelledStatusID"] = await GetStatusId("Cancelled");
            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;

            return View(member);
        }

        [Authorize(Policy = "SalesOrAdmin")]
        public async Task<IActionResult> Create(string? returnURL)
        {
            ViewData["MembershipStatusID"] = new SelectList(
                await _context.MembershipStatuses
                    .Where(s => s.Name != "Archived" && s.Name != "Cancelled")
                    .OrderBy(s => s.Name)
                    .ToListAsync(),
                "ID", "Name");

            ViewData["MembershipTypeID"] = new SelectList(
                await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                "ID", "Name");

            int? standardTypeID = await _context.MembershipTypes
                .Where(mt => mt.Name == "Standard Business")
                .Select(mt => (int?)mt.ID)
                .FirstOrDefaultAsync();

            ViewData["ProvinceList"] = GetProvincesList("Ontario");
            await PopulateCancellationReasonList();

            int? activeID = await _context.MembershipStatuses
                .Where(s => s.Name == "Active")
                .Select(s => (int?)s.ID)
                .FirstOrDefaultAsync();

            var vm = new MemberEditVM
            {
                MembershipStatusID = activeID ?? 0,
                MembershipTypeID = standardTypeID ?? 0,
                RenewalDate = DateTime.Today.AddYears(1),
                Province = "Ontario",
                City = "Niagara-on-the-Lake",
                IsDiscountParticipant = true
            };

            vm.AnnualFee = await CalculateAnnualFeeAsync(vm.MembershipTypeID, vm.EmployeeCount);

            PopulateAssignedSubCategoryData(new Member { MemberClassifications = new List<MemberClassification>() });
            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(vm);
        }

        [HttpPost]
        [Authorize(Policy = "SalesOrAdmin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MemberEditVM vm, string? returnURL)
        {
            if (vm.SelectedSubCategoryIDs == null || !vm.SelectedSubCategoryIDs.Any())
            {
                ModelState.AddModelError(nameof(vm.SelectedSubCategoryIDs), "At least one category selection is required.");
            }

            int cancelledStatusID = await GetStatusId("Cancelled");
            if (vm.MembershipStatusID == cancelledStatusID && !vm.CancellationReasonID.HasValue)
            {
                ModelState.AddModelError("CancellationReasonID", "A cancellation reason is required when status is set to Cancelled.");
            }
            else
            {
                ModelState.Remove("CancellationReasonID");
                ModelState.Remove("CancellationReason");
            }

            if (await BusinessNameExistsAsync(vm.BusinessName))
            {
                ModelState.AddModelError(nameof(vm.BusinessName), "Duplicate Business Name Detected. Please use a different business name.");
            }

            vm.AnnualFee = await CalculateAnnualFeeAsync(vm.MembershipTypeID, vm.EmployeeCount);

            if (!ModelState.IsValid)
            {
                ViewData["MembershipStatusID"] = new SelectList(
                    await _context.MembershipStatuses
                        .Where(s => s.Name != "Archived" && s.Name != "Cancelled")
                        .OrderBy(s => s.Name)
                        .ToListAsync(),
                    "ID", "Name", vm.MembershipStatusID);

                ViewData["MembershipTypeID"] = new SelectList(
                    await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                    "ID", "Name", vm.MembershipTypeID);

                ViewData["ProvinceList"] = GetProvincesList(vm.Province);
                await PopulateCancellationReasonList(vm.CancellationReasonID);

                var dummyMember = new Member
                {
                    MemberClassifications = vm.SelectedSubCategoryIDs?
                        .Select(id => new MemberClassification { MembershipSubCategoryID = id })
                        .ToList() ?? new List<MemberClassification>()
                };
                PopulateAssignedSubCategoryData(dummyMember);

                ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
                return View(vm);
            }

            try
            {
                var member = new Member
                {
                    BusinessName = vm.BusinessName.Trim(),
                    StreetAddress = vm.StreetAddress.Trim(),
                    City = vm.City.Trim(),
                    Province = vm.Province.Trim(),
                    PostalCode = vm.PostalCode?.Trim().ToUpper(),
                    EmployeeCount = vm.EmployeeCount,
                    AnnualFee = await CalculateAnnualFeeAsync(vm.MembershipTypeID, vm.EmployeeCount),
                    RenewalDate = vm.RenewalDate,
                    IsDiscountParticipant = vm.IsDiscountParticipant,
                    MembershipStatusID = vm.MembershipStatusID,
                    MembershipTypeID = vm.MembershipTypeID,
                    CancellationReasonID = vm.CancellationReasonID,
                    WebsiteUrl = vm.WebsiteUrl,
                    InstagramUrl = vm.InstagramUrl,
                    FacebookUrl = vm.FacebookUrl,
                    LinkedInUrl = vm.LinkedInUrl,
                    DateJoined = DateTime.Now,
                    MemberClassifications = new List<MemberClassification>()
                };

                foreach (var subId in vm.SelectedSubCategoryIDs)
                {
                    member.MemberClassifications.Add(new MemberClassification
                    {
                        MembershipSubCategoryID = subId
                    });
                }

                _context.Members.Add(member);
                await _context.SaveChangesAsync();

                var contact = new Contact
                {
                    FirstName = vm.ContactFirstName.Trim(),
                    MiddleName = vm.ContactMiddleName,
                    LastName = vm.ContactLastName.Trim(),
                    Email = vm.ContactEmail.Trim(),
                    Phone = vm.ContactPhone.Trim(),
                    Extension = string.IsNullOrWhiteSpace(vm.ContactExtension) ? null : vm.ContactExtension.Trim(),
                    JobTitle = vm.ContactJobTitle,
                    MemberID = member.ID
                };
                _context.Contacts.Add(contact);
                await _context.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(vm.NewNote))
                {
                    _context.MemberNotes.Add(new MemberNote
                    {
                        MemberID = member.ID,
                        Content = vm.NewNote.Trim(),
                        CreatedDate = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = $"Member created: {member.BusinessName}";
                return RedirectToAction(nameof(Details), new { id = member.ID, returnURL });
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(nameof(vm.BusinessName), "Duplicate Business Name Detected. Please use a different business name.");

                ViewData["MembershipStatusID"] = new SelectList(
                    await _context.MembershipStatuses
                        .Where(s => s.Name != "Archived" && s.Name != "Cancelled")
                        .OrderBy(s => s.Name)
                        .ToListAsync(),
                    "ID", "Name", vm.MembershipStatusID);

                ViewData["MembershipTypeID"] = new SelectList(
                    await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                    "ID", "Name", vm.MembershipTypeID);

                ViewData["ProvinceList"] = GetProvincesList(vm.Province);
                await PopulateCancellationReasonList(vm.CancellationReasonID);

                var dummyMember = new Member
                {
                    MemberClassifications = vm.SelectedSubCategoryIDs?
                        .Select(id => new MemberClassification { MembershipSubCategoryID = id })
                        .ToList() ?? new List<MemberClassification>()
                };
                PopulateAssignedSubCategoryData(dummyMember);

                ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
                return View(vm);
            }
            catch
            {
                TempData["Error"] = "Unable to save this member right now. Please review the information and try again.";

                ViewData["MembershipStatusID"] = new SelectList(
                    await _context.MembershipStatuses
                        .Where(s => s.Name != "Archived" && s.Name != "Cancelled")
                        .OrderBy(s => s.Name)
                        .ToListAsync(),
                    "ID", "Name", vm.MembershipStatusID);

                ViewData["MembershipTypeID"] = new SelectList(
                    await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                    "ID", "Name", vm.MembershipTypeID);

                ViewData["ProvinceList"] = GetProvincesList(vm.Province);
                await PopulateCancellationReasonList(vm.CancellationReasonID);

                var dummyMember = new Member
                {
                    MemberClassifications = vm.SelectedSubCategoryIDs?
                        .Select(id => new MemberClassification { MembershipSubCategoryID = id })
                        .ToList() ?? new List<MemberClassification>()
                };
                PopulateAssignedSubCategoryData(dummyMember);

                ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
                return View(vm);
            }
        }

        [Authorize(Policy = "SalesOrAdmin")]
        public async Task<IActionResult> Edit(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            var member = await _context.Members
                .Include(m => m.Contacts)
                .Include(m => m.MemberClassifications)
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null) return NotFound();

            ViewData["CityList"] = await _context.Members
                .Select(m => m.City)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var primary = member.Contacts.OrderBy(c => c.ID).FirstOrDefault();
            var vm = MemberEditVM.FromMember(member, primary);
            vm.SelectedSubCategoryIDs = member.MemberClassifications.Select(mc => mc.MembershipSubCategoryID).ToList();
            vm.CancellationReasonID = member.CancellationReasonID;

            ViewData["ExpiredStatusID"] = await GetStatusId("Expired");
            ViewData["CancelledStatusID"] = await GetStatusId("Cancelled");
            ViewData["MembershipStatusID"] = new SelectList(
                await _context.MembershipStatuses.Where(s => s.Name != "Archived").OrderBy(s => s.Name).ToListAsync(),
                "ID", "Name", vm.MembershipStatusID);

            ViewData["MembershipTypeID"] = new SelectList(
                await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                "ID", "Name", vm.MembershipTypeID);

            ViewData["ProvinceList"] = GetProvincesList(vm.Province);
            ViewData["Notes"] = await _context.MemberNotes
                .Where(n => n.MemberID == member.ID)
                .OrderByDescending(n => n.CreatedDate)
                .ToListAsync();

            await PopulateCancellationReasonList(member.CancellationReasonID);
            PopulateAssignedSubCategoryData(member);
            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(vm);
        }

        [HttpPost]
        [Authorize(Policy = "SalesOrAdmin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string? returnURL, MemberEditVM vm)
        {
            if (id != vm.ID) return NotFound();

            var member = await _context.Members
                .Include(m => m.Contacts)
                .Include(m => m.MemberClassifications)
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null) return NotFound();

            if (vm.RenewalDate.Date < member.DateJoined.Date)
            {
                ModelState.AddModelError(nameof(vm.RenewalDate), "Renewal date cannot be before the join date.");
            }

            if (vm.SelectedSubCategoryIDs == null || !vm.SelectedSubCategoryIDs.Any())
            {
                ModelState.AddModelError(nameof(vm.SelectedSubCategoryIDs), "At least one category selection is required.");
            }

            int cancelledStatusID = await GetStatusId("Cancelled");
            if (vm.MembershipStatusID == cancelledStatusID && !vm.CancellationReasonID.HasValue)
            {
                ModelState.AddModelError("CancellationReasonID", "A reason is required to cancel this membership.");
            }
            else
            {
                ModelState.Remove("CancellationReasonID");
                ModelState.Remove("CancellationReason");
            }

            if (await BusinessNameExistsAsync(vm.BusinessName, vm.ID))
            {
                ModelState.AddModelError(nameof(vm.BusinessName), "Duplicate Business Name Detected. Please use a different business name.");
            }

            vm.AnnualFee = await CalculateAnnualFeeAsync(vm.MembershipTypeID, vm.EmployeeCount);

            if (!ModelState.IsValid)
            {
                ViewData["CityList"] = await _context.Members
                    .Select(m => m.City)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync();

                ViewData["MembershipStatusID"] = new SelectList(
                    await _context.MembershipStatuses.Where(s => s.Name != "Archived").ToListAsync(),
                    "ID", "Name", vm.MembershipStatusID);

                ViewData["MembershipTypeID"] = new SelectList(
                    await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                    "ID", "Name", vm.MembershipTypeID);

                ViewData["ExpiredStatusID"] = await GetStatusId("Expired");
                ViewData["CancelledStatusID"] = await GetStatusId("Cancelled");
                ViewData["ProvinceList"] = GetProvincesList(vm.Province);
                ViewData["Notes"] = await _context.MemberNotes
                    .Where(n => n.MemberID == member.ID)
                    .OrderByDescending(n => n.CreatedDate)
                    .ToListAsync();

                await PopulateCancellationReasonList(vm.CancellationReasonID);

                var dummyMember = new Member
                {
                    MemberClassifications = vm.SelectedSubCategoryIDs
                        .Select(idVal => new MemberClassification { MembershipSubCategoryID = idVal })
                        .ToList()
                };
                PopulateAssignedSubCategoryData(dummyMember);

                ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
                return View(vm);
            }

            try
            {
                _context.Entry(member).Property("RowVersion").OriginalValue = vm.RowVersion;

                member.BusinessName = vm.BusinessName.Trim();
                member.StreetAddress = vm.StreetAddress.Trim();
                member.City = vm.City.Trim();
                member.Province = vm.Province.Trim();
                member.PostalCode = vm.PostalCode?.Trim().ToUpper();
                member.EmployeeCount = vm.EmployeeCount;
                member.AnnualFee = await CalculateAnnualFeeAsync(vm.MembershipTypeID, vm.EmployeeCount);
                member.RenewalDate = vm.RenewalDate;
                member.IsDiscountParticipant = vm.IsDiscountParticipant;
                member.MembershipStatusID = vm.MembershipStatusID;
                member.MembershipTypeID = vm.MembershipTypeID;
                member.CancellationReasonID = vm.CancellationReasonID;
                member.WebsiteUrl = vm.WebsiteUrl;
                member.InstagramUrl = vm.InstagramUrl;
                member.FacebookUrl = vm.FacebookUrl;
                member.LinkedInUrl = vm.LinkedInUrl;
                member.LastUpdated = DateTime.Now;

                member.MemberClassifications.Clear();
                foreach (var subCatId in vm.SelectedSubCategoryIDs)
                {
                    member.MemberClassifications.Add(new MemberClassification
                    {
                        MembershipSubCategoryID = subCatId,
                        MemberID = member.ID
                    });
                }

                var primary = member.Contacts.OrderBy(c => c.ID).FirstOrDefault() ?? new Contact { MemberID = member.ID };
                primary.FirstName = vm.ContactFirstName.Trim();
                primary.MiddleName = vm.ContactMiddleName;
                primary.LastName = vm.ContactLastName.Trim();
                primary.Email = vm.ContactEmail.Trim();
                primary.Phone = vm.ContactPhone.Trim();
                primary.Extension = string.IsNullOrWhiteSpace(vm.ContactExtension) ? null : vm.ContactExtension.Trim();
                primary.JobTitle = vm.ContactJobTitle;

                if (primary.ID != 0)
                {
                    _context.Entry(primary).State = EntityState.Modified;
                }
                else
                {
                    _context.Contacts.Add(primary);
                }

                await _context.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(vm.NewNote))
                {
                    _context.MemberNotes.Add(new MemberNote
                    {
                        MemberID = member.ID,
                        Content = vm.NewNote.Trim(),
                        CreatedDate = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = $"Member updated: {member.BusinessName}";
                return Redirect(returnURL ?? Url.Action(nameof(Details), new { id = member.ID })!);
            }
            catch (DbUpdateConcurrencyException)
            {
                var databaseEntry = await _context.Members
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.ID == vm.ID);

                if (databaseEntry == null)
                {
                    ModelState.AddModelError(string.Empty, "This member was deleted by another user.");
                }
                else
                {
                    vm.RowVersion = databaseEntry.RowVersion;
                    ModelState.Remove(nameof(vm.RowVersion));
                    ModelState.AddModelError(string.Empty,
                        "This record was changed by another user after you opened it. Review the current values and save again.");
                }

                ViewData["CityList"] = await _context.Members
                    .Select(m => m.City)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync();

                ViewData["MembershipStatusID"] = new SelectList(
                    await _context.MembershipStatuses.Where(s => s.Name != "Archived").ToListAsync(),
                    "ID", "Name", vm.MembershipStatusID);

                ViewData["MembershipTypeID"] = new SelectList(
                    await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                    "ID", "Name", vm.MembershipTypeID);

                ViewData["ExpiredStatusID"] = await GetStatusId("Expired");
                ViewData["CancelledStatusID"] = await GetStatusId("Cancelled");
                ViewData["ProvinceList"] = GetProvincesList(vm.Province);
                ViewData["Notes"] = await _context.MemberNotes
                    .Where(n => n.MemberID == member.ID)
                    .OrderByDescending(n => n.CreatedDate)
                    .ToListAsync();

                await PopulateCancellationReasonList(vm.CancellationReasonID);

                var dummyMember = new Member
                {
                    MemberClassifications = vm.SelectedSubCategoryIDs
                        .Select(idVal => new MemberClassification { MembershipSubCategoryID = idVal })
                        .ToList()
                };
                PopulateAssignedSubCategoryData(dummyMember);

                ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
                TempData["Error"] = "Another user updated this record. Please review and save again.";
                return View(vm);
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(nameof(vm.BusinessName), "Duplicate Business Name Detected. Please use a different business name.");

                ViewData["CityList"] = await _context.Members
                    .Select(m => m.City)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync();

                ViewData["MembershipStatusID"] = new SelectList(
                    await _context.MembershipStatuses.Where(s => s.Name != "Archived").ToListAsync(),
                    "ID", "Name", vm.MembershipStatusID);

                ViewData["MembershipTypeID"] = new SelectList(
                    await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                    "ID", "Name", vm.MembershipTypeID);

                ViewData["ExpiredStatusID"] = await GetStatusId("Expired");
                ViewData["CancelledStatusID"] = await GetStatusId("Cancelled");
                ViewData["ProvinceList"] = GetProvincesList(vm.Province);
                ViewData["Notes"] = await _context.MemberNotes
                    .Where(n => n.MemberID == member.ID)
                    .OrderByDescending(n => n.CreatedDate)
                    .ToListAsync();

                await PopulateCancellationReasonList(vm.CancellationReasonID);

                var dummyMember = new Member
                {
                    MemberClassifications = vm.SelectedSubCategoryIDs
                        .Select(idVal => new MemberClassification { MembershipSubCategoryID = idVal })
                        .ToList()
                };
                PopulateAssignedSubCategoryData(dummyMember);

                ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
                return View(vm);
            }
            catch
            {
                TempData["Error"] = "Update failed.";
                return RedirectToAction(nameof(Edit), new { id, returnURL });
            }
        }

        [Authorize(Policy = "FinanceOrAdmin")]
        public async Task<IActionResult> Archive(int? id, string? returnURL)
        {
            if (id == null) return NotFound();

            var member = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.CancellationReason)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ID == id);

            if (member == null) return NotFound();

            int expiredStatusID = await GetStatusId("Expired");
            int cancelledStatusID = await GetStatusId("Cancelled");

            if (!CanArchive(member, expiredStatusID, cancelledStatusID))
            {
                TempData["Error"] = "Only expired or cancelled memberships can be archived.";
                return RedirectToAction(nameof(Details), new { id = member.ID });
            }

            ViewData["returnURL"] = returnURL ?? Url.Action(nameof(Index))!;
            return View(member);
        }

        [HttpPost, ActionName("Archive")]
        [Authorize(Policy = "FinanceOrAdmin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ArchiveConfirmed(int id, string? returnURL)
        {
            var member = await _context.Members.FirstOrDefaultAsync(m => m.ID == id);
            if (member == null) return NotFound();

            int expiredStatusID = await GetStatusId("Expired");
            int cancelledStatusID = await GetStatusId("Cancelled");

            if (!CanArchive(member, expiredStatusID, cancelledStatusID))
            {
                TempData["Error"] = "Only expired or cancelled memberships can be archived.";
                return RedirectToAction(nameof(Details), new { id, returnURL });
            }

            try
            {
                member.MembershipStatusID = await GetStatusId("Archived");
                member.LastUpdated = DateTime.Now;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Archived: {member.BusinessName}";
                return Redirect(returnURL ?? Url.Action(nameof(Index))!);
            }
            catch
            {
                TempData["Error"] = "Archive failed.";
                return RedirectToAction(nameof(Details), new { id, returnURL });
            }
        }

        public async Task<IActionResult> DownloadCsv(
            string? SearchString,
            int? statusID,
            string? city,
            int? categoryID,
            int? subCategoryID,
            DateTime? renewalFrom,
            DateTime? renewalTo)
        {
            var members = await BuildMembersQuery(
                    SearchString,
                    statusID,
                    city,
                    categoryID,
                    subCategoryID,
                    renewalFrom,
                    renewalTo)
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine(GetFullCsvHeader());

            foreach (var m in members)
            {
                builder.AppendLine(GenerateFullCsvRow(m));
            }

            string fileName = members.Count == 0
                ? "Current_Result_Empty.csv"
                : "Current_Result.csv";

            return File(
                Encoding.UTF8.GetBytes(builder.ToString()),
                "text/csv",
                fileName);
        }

        public async Task<IActionResult> DownloadCancelledReport()
        {
            int cancelledStatusID = await GetStatusId("Cancelled");

            var cancelledMembers = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.CancellationReason)
                .Include(m => m.Contacts)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc!.MembershipCategory)
                .Where(m => m.MembershipStatusID == cancelledStatusID)
                .AsNoTracking()
                .ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine($"{GetFullCsvHeader()},CancellationReason");

            foreach (var m in cancelledMembers)
            {
                builder.AppendLine($"{GenerateFullCsvRow(m)},{Escape(m.CancellationReason?.Reason ?? "Not Specified")}");
            }

            return File(
                Encoding.UTF8.GetBytes(builder.ToString()),
                "text/csv",
                $"Cancelled_Members_Report_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> DownloadRenewalReport(int days)
        {
            if (days != 30 && days != 60 && days != 90)
            {
                TempData["Error"] = "Invalid renewal timeframe selected.";
                return RedirectToAction(nameof(Index));
            }

            DateTime today = DateTime.Today;
            DateTime targetDate = today.AddDays(days);
            int activeStatusID = await GetStatusId("Active");

            var renewingMembers = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.Contacts)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc!.MembershipCategory)
                .Where(m => m.MembershipStatusID == activeStatusID
                         && m.RenewalDate >= today
                         && m.RenewalDate <= targetDate)
                .OrderBy(m => m.RenewalDate)
                .AsNoTracking()
                .ToListAsync();

            var builder = new StringBuilder();
            builder.AppendLine($"{GetFullCsvHeader()},DaysUntilRenewal");

            foreach (var m in renewingMembers)
            {
                int daysRemaining = (m.RenewalDate - today).Days;
                builder.AppendLine($"{GenerateFullCsvRow(m)},{daysRemaining}");
            }

            return File(
                Encoding.UTF8.GetBytes(builder.ToString()),
                "text/csv",
                $"Upcoming_Renewals_{days}Days_{DateTime.Now:yyyyMMdd}.csv");
        }

        [HttpPost]
        [Authorize(Policy = "SalesOrAdmin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadCsv(IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                TempData["Error"] = "Please select a CSV file to upload.";
                return RedirectToAction(nameof(Index));
            }

            var statusMap = await _context.MembershipStatuses
                .AsNoTracking()
                .ToDictionaryAsync(s => s.Name.Trim().ToUpper(), s => s.ID);

            var typeMap = await _context.MembershipTypes
                .AsNoTracking()
                .ToDictionaryAsync(t => t.Name.Trim().ToUpper(), t => t.ID);

            var subCatMap = await _context.MembershipSubCategories
                .Include(sc => sc.MembershipCategory)
                .AsNoTracking()
                .ToListAsync();

            int defaultStatus = statusMap.Values.FirstOrDefault();

            var existingMembers = await _context.Members
                .Include(m => m.MemberClassifications)
                .Include(m => m.Contacts)
                .ToDictionaryAsync(m => m.BusinessName.Trim().ToUpper(), m => m);

            int createdCount = 0;
            int updatedCount = 0;
            int skippedCount = 0;

            List<string> errorLines = new();
            HashSet<string> seenBusinessNamesInFile = new();

            using var reader = new StreamReader(csvFile.OpenReadStream());
            await reader.ReadLineAsync();

            int rowNumber = 1;

            while (!reader.EndOfStream)
            {
                rowNumber++;
                string? line = await reader.ReadLineAsync();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    var v = line.Split(',');

                    if (v.Length < 24)
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber}: Expected 24 columns but found {v.Length}.");
                        continue;
                    }

                    string businessName = v[0].Replace("\"", "").Trim();
                    string firstName = v[1].Replace("\"", "").Trim();
                    string lastName = v[2].Replace("\"", "").Trim();
                    string email = v[3].Replace("\"", "").Trim();
                    string phone = v[4].Replace("\"", "").Trim();
                    string extension = v[5].Replace("\"", "").Trim();
                    string jobTitle = v[6].Replace("\"", "").Trim();
                    string streetAddress = v[7].Replace("\"", "").Trim();
                    string city = v[8].Replace("\"", "").Trim();
                    string province = v[9].Replace("\"", "").Trim();
                    string postalCode = v[10].Replace("\"", "").Trim().ToUpper();
                    string employeesRaw = v[11].Replace("\"", "").Trim();
                    string membershipTypeRaw = v[12].Replace("\"", "").Trim();
                    string feeRaw = v[13].Replace("\"", "").Trim();
                    string renewalRaw = v[14].Replace("\"", "").Trim();
                    string statusRaw = v[15].Replace("\"", "").Trim();
                    string discountRaw = v[16].Replace("\"", "").Trim();
                    string joinedRaw = v[17].Replace("\"", "").Trim();
                    string website = v[18].Replace("\"", "").Trim();
                    string linkedIn = v[19].Replace("\"", "").Trim();
                    string instagram = v[20].Replace("\"", "").Trim();
                    string facebook = v[21].Replace("\"", "").Trim();
                    string categoryName = v[22].Replace("\"", "").Trim();
                    string subCategoryName = v[23].Replace("\"", "").Trim();

                    if (string.IsNullOrWhiteSpace(businessName))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber}: BusinessName is required.");
                        continue;
                    }

                    string normalizedBusinessName = businessName.Trim().ToUpper();
                    if (seenBusinessNamesInFile.Contains(normalizedBusinessName))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber} ({businessName}): Duplicate business name found in uploaded file.");
                        continue;
                    }
                    seenBusinessNamesInFile.Add(normalizedBusinessName);

                    if (string.IsNullOrWhiteSpace(streetAddress) ||
                        string.IsNullOrWhiteSpace(city) ||
                        string.IsNullOrWhiteSpace(province) ||
                        string.IsNullOrWhiteSpace(postalCode))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber} ({businessName}): Missing address fields.");
                        continue;
                    }

                    if (!int.TryParse(employeesRaw, out int employeeCount))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber} ({businessName}): Invalid Employees value '{employeesRaw}'.");
                        continue;
                    }

                    if (!double.TryParse(feeRaw, out double annualFee))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber} ({businessName}): Invalid Fee value '{feeRaw}'.");
                        continue;
                    }

                    if (!DateTime.TryParse(renewalRaw, out DateTime renewalDate))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber} ({businessName}): Invalid Renewal date '{renewalRaw}'.");
                        continue;
                    }

                    if (!DateTime.TryParse(joinedRaw, out DateTime joinedDate))
                    {
                        joinedDate = DateTime.Today;
                    }

                    bool isDiscountParticipant = bool.TryParse(discountRaw, out bool discountFlag) && discountFlag;

                    int membershipStatusID = defaultStatus;
                    if (!string.IsNullOrWhiteSpace(statusRaw))
                    {
                        if (!statusMap.TryGetValue(statusRaw.ToUpper(), out membershipStatusID))
                        {
                            skippedCount++;
                            errorLines.Add($"Row {rowNumber} ({businessName}): Unknown Status '{statusRaw}'.");
                            continue;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(membershipTypeRaw))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber} ({businessName}): MembershipType is required.");
                        continue;
                    }

                    if (!typeMap.TryGetValue(membershipTypeRaw.ToUpper(), out int membershipTypeID))
                    {
                        skippedCount++;
                        errorLines.Add($"Row {rowNumber} ({businessName}): Unknown MembershipType '{membershipTypeRaw}'.");
                        continue;
                    }

                    existingMembers.TryGetValue(normalizedBusinessName, out var member);
                    bool isNew = member == null;

                    if (isNew)
                    {
                        member = new Member
                        {
                            BusinessName = businessName
                        };
                        _context.Members.Add(member);
                    }

                    member.BusinessName = businessName;
                    member.StreetAddress = streetAddress;
                    member.City = city;
                    member.Province = province;
                    member.PostalCode = postalCode;
                    member.EmployeeCount = employeeCount;
                    member.MembershipTypeID = membershipTypeID;
                    member.AnnualFee = annualFee;
                    member.RenewalDate = renewalDate;
                    member.MembershipStatusID = membershipStatusID;
                    member.IsDiscountParticipant = isDiscountParticipant;
                    member.DateJoined = joinedDate;
                    member.WebsiteUrl = string.IsNullOrWhiteSpace(website) ? null : website;
                    member.LinkedInUrl = string.IsNullOrWhiteSpace(linkedIn) ? null : linkedIn;
                    member.InstagramUrl = string.IsNullOrWhiteSpace(instagram) ? null : instagram;
                    member.FacebookUrl = string.IsNullOrWhiteSpace(facebook) ? null : facebook;

                    var parsedSubCategories = string.IsNullOrWhiteSpace(subCategoryName)
                        ? new List<string>()
                        : subCategoryName.Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => x.Trim().ToUpper())
                            .Distinct()
                            .ToList();

                    if (parsedSubCategories.Any())
                    {
                        var matchedSubs = subCatMap
                            .Where(sc => parsedSubCategories.Contains(sc.Name.Trim().ToUpper()))
                            .ToList();

                        foreach (var matchedSub in matchedSubs)
                        {
                            if (!member.MemberClassifications.Any(mc => mc.MembershipSubCategoryID == matchedSub.ID))
                            {
                                member.MemberClassifications.Add(new MemberClassification
                                {
                                    MembershipSubCategoryID = matchedSub.ID
                                });
                            }
                        }
                    }

                    await _context.SaveChangesAsync();

                    if (!string.IsNullOrWhiteSpace(email))
                    {
                        var existingContact = await _context.Contacts
                            .FirstOrDefaultAsync(c => c.MemberID == member.ID && c.Email == email);

                        if (existingContact == null)
                        {
                            _context.Contacts.Add(new Contact
                            {
                                MemberID = member.ID,
                                FirstName = firstName,
                                LastName = lastName,
                                Email = email,
                                Phone = phone,
                                Extension = string.IsNullOrWhiteSpace(extension) ? null : extension,
                                JobTitle = string.IsNullOrWhiteSpace(jobTitle) ? null : jobTitle
                            });
                        }
                        else
                        {
                            existingContact.FirstName = firstName;
                            existingContact.LastName = lastName;
                            existingContact.Phone = phone;
                            existingContact.Extension = string.IsNullOrWhiteSpace(extension) ? null : extension;
                            existingContact.JobTitle = string.IsNullOrWhiteSpace(jobTitle) ? null : jobTitle;
                        }

                        await _context.SaveChangesAsync();
                    }

                    if (isNew)
                    {
                        createdCount++;
                        existingMembers[normalizedBusinessName] = member;
                    }
                    else
                    {
                        updatedCount++;
                    }
                }
                catch (Exception ex)
                {
                    skippedCount++;
                    errorLines.Add($"Row {rowNumber}: {ex.Message}");
                }
            }

            if (errorLines.Any())
            {
                var preview = string.Join(" | ", errorLines.Take(8));
                TempData["Error"] = $"CSV import finished with issues. Created: {createdCount}, Updated: {updatedCount}, Skipped: {skippedCount}. Details: {preview}";
            }
            else
            {
                TempData["Success"] = $"CSV import completed. Created: {createdCount}, Updated: {updatedCount}, Skipped: {skippedCount}.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}