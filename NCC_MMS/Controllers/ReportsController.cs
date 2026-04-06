using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.ViewModels;
using System.Text;

namespace NCC_MMS.Controllers
{
    [Authorize(Roles = "Admin,Sales,Finance,Manager")]
    public class ReportsController : Controller
    {
        private readonly ChamberContext _context;

        public ReportsController(ChamberContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new ReportBuilderVM
            {
                CompareYear1 = DateTime.Today.Year - 1,
                CompareYear2 = DateTime.Today.Year,
                ComparisonMetric = "MembersJoined",
                CompareMode = "AnnualSummary",
                YearOverYearViewType = "table"
            };

            await PopulateLists(vm);
            PopulateColumnOptions(vm);

            vm.SelectedColumns = GetDefaultColumns(vm.ReportType);
            SyncColumnChecks(vm);
            SetReportMeta(vm);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ReportBuilderVM vm, string actionButton)
        {
            await PopulateLists(vm);
            PopulateColumnOptions(vm);

            if (vm.SelectedColumns == null || !vm.SelectedColumns.Any())
                vm.SelectedColumns = GetDefaultColumns(vm.ReportType);

            SyncColumnChecks(vm);

            if (actionButton == "Reset")
            {
                var resetVm = new ReportBuilderVM
                {
                    CompareYear1 = DateTime.Today.Year - 1,
                    CompareYear2 = DateTime.Today.Year,
                    ComparisonMetric = "MembersJoined",
                    CompareMode = "AnnualSummary",
                    YearOverYearViewType = "table"
                };

                await PopulateLists(resetVm);
                PopulateColumnOptions(resetVm);
                resetVm.SelectedColumns = GetDefaultColumns(resetVm.ReportType);
                SyncColumnChecks(resetVm);
                SetReportMeta(resetVm);
                return View(resetVm);
            }

            vm.Rows = await BuildRows(vm);
            vm.ResultCount = vm.Rows.Count;
            SetReportMeta(vm);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DownloadCsv(ReportBuilderVM vm)
        {
            await PopulateLists(vm);
            PopulateColumnOptions(vm);

            if (vm.SelectedColumns == null || !vm.SelectedColumns.Any())
                vm.SelectedColumns = GetDefaultColumns(vm.ReportType);

            var rows = await BuildRows(vm);
            SetReportMeta(vm);

            var sb = new StringBuilder();
            sb.AppendLine(vm.ReportTitle);
            sb.AppendLine($"Generated On,{DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            foreach (var filter in vm.AppliedFilters)
            {
                sb.AppendLine($"Filter,{Escape(filter)}");
            }

            sb.AppendLine();
            sb.AppendLine(string.Join(",", vm.SelectedColumns.Select(GetColumnHeading)));

            foreach (var row in rows)
            {
                sb.AppendLine(BuildCsvRow(row, vm.SelectedColumns));
            }

            string fileName = $"Reports_{vm.ReportType}_{DateTime.Now:yyyyMMdd}.csv";
            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", fileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Print(ReportBuilderVM vm)
        {
            await PopulateLists(vm);
            PopulateColumnOptions(vm);

            if (vm.SelectedColumns == null || !vm.SelectedColumns.Any())
                vm.SelectedColumns = GetDefaultColumns(vm.ReportType);

            vm.Rows = await BuildRows(vm);
            vm.ResultCount = vm.Rows.Count;
            SetReportMeta(vm);

            return View("Print", vm);
        }

        private async Task PopulateLists(ReportBuilderVM vm)
        {
            vm.ReportTypeList = new SelectList(
                new List<SelectListItem>
                {
                    new SelectListItem { Value = "Members", Text = "Members Report" },
                    new SelectListItem { Value = "Renewals", Text = "Renewals Report" },
                    new SelectListItem { Value = "Cancelled", Text = "Cancelled Members Report" },
                    new SelectListItem { Value = "Discounts", Text = "Discounts Report" },
                    new SelectListItem { Value = "DiscountParticipation", Text = "Discount Participation Summary" },
                    new SelectListItem { Value = "RevenueByType", Text = "Revenue by Membership Type" },
                    new SelectListItem { Value = "CategoryBreakdown", Text = "Category Breakdown" },
                    new SelectListItem { Value = "SubCategoryBreakdown", Text = "Subcategory Breakdown" },
                    new SelectListItem { Value = "YearOverYear", Text = "Year over Year Report" }
                },
                "Value", "Text", vm.ReportType);

            vm.StatusList = new SelectList(
                await _context.MembershipStatuses.OrderBy(s => s.Name).ToListAsync(),
                "ID", "Name", vm.MembershipStatusID);

            vm.CategoryList = new SelectList(
                await _context.MembershipCategories.OrderBy(c => c.Name).ToListAsync(),
                "ID", "Name", vm.MembershipCategoryID);

            vm.SubCategoryList = new SelectList(
                await _context.MembershipSubCategories.OrderBy(sc => sc.Name).ToListAsync(),
                "ID", "Name", vm.MembershipSubCategoryID);

            vm.MembershipTypeList = new SelectList(
                await _context.MembershipTypes.OrderBy(mt => mt.Name).ToListAsync(),
                "ID", "Name", vm.MembershipTypeID);

            vm.CancellationReasonList = new SelectList(
                await _context.CancellationReasons.OrderBy(cr => cr.Reason).ToListAsync(),
                "ID", "Reason", vm.CancellationReasonID);

            vm.MemberList = new SelectList(
                await _context.Members.OrderBy(m => m.BusinessName).ToListAsync(),
                "ID", "BusinessName", vm.MemberID);

            vm.CityList = new SelectList(
                await _context.Members
                    .Select(m => m.City)
                    .Where(c => !string.IsNullOrEmpty(c))
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync(),
                vm.City);

            vm.RenewalWindowList = new SelectList(
                new List<SelectListItem>
                {
                    new SelectListItem { Value = "", Text = "Custom Date Range" },
                    new SelectListItem { Value = "30", Text = "Due in Next 30 Days" },
                    new SelectListItem { Value = "60", Text = "Due in Next 60 Days" },
                    new SelectListItem { Value = "90", Text = "Due in Next 90 Days" }
                },
                "Value", "Text", vm.RenewalWindowDays);

            vm.ComparisonMetricList = new SelectList(
                new List<SelectListItem>
                {
                    new SelectListItem { Value = "MembersJoined", Text = "Members Joined" },
                    new SelectListItem { Value = "RenewalRevenue", Text = "Renewal Revenue" },
                    new SelectListItem { Value = "CancelledMembers", Text = "Cancelled Members" },
                    new SelectListItem { Value = "DiscountOffersCreated", Text = "Discount Offers Created" },
                    new SelectListItem { Value = "DiscountParticipants", Text = "Discount Participants" }
                },
                "Value", "Text", vm.ComparisonMetric);

            var currentYear = DateTime.Today.Year;
            var years = Enumerable.Range(currentYear - 5, 7)
                .Select(y => new SelectListItem { Value = y.ToString(), Text = y.ToString() })
                .ToList();

            vm.CompareYear1List = new SelectList(years, "Value", "Text", vm.CompareYear1);
            vm.CompareYear2List = new SelectList(years, "Value", "Text", vm.CompareYear2);

            vm.CompareModeList = new SelectList(
                new List<SelectListItem>
                {
                    new SelectListItem { Value = "AnnualSummary", Text = "Annual Summary" },
                    new SelectListItem { Value = "MonthlyComparison", Text = "Monthly Comparison" }
                },
                "Value", "Text", vm.CompareMode);

            vm.YearOverYearViewTypeList = new SelectList(
                new List<SelectListItem>
                {
                    new SelectListItem { Value = "table", Text = "Table View" },
                    new SelectListItem { Value = "bar", Text = "Bar Chart" },
                    new SelectListItem { Value = "line", Text = "Line Chart" }
                },
                "Value", "Text", vm.YearOverYearViewType);
        }

        private void PopulateColumnOptions(ReportBuilderVM vm)
        {
            vm.ColumnOptions = new List<ColumnOptionVM>
            {
                new ColumnOptionVM { Value = "BusinessName", Text = "Business Name" },
                new ColumnOptionVM { Value = "ContactName", Text = "Contact Name" },
                new ColumnOptionVM { Value = "Email", Text = "Email" },
                new ColumnOptionVM { Value = "Phone", Text = "Phone" },
                new ColumnOptionVM { Value = "City", Text = "City" },
                new ColumnOptionVM { Value = "Status", Text = "Status" },
                new ColumnOptionVM { Value = "MembershipType", Text = "Membership Type" },
                new ColumnOptionVM { Value = "Category", Text = "Category" },
                new ColumnOptionVM { Value = "SubCategory", Text = "Subcategory" },
                new ColumnOptionVM { Value = "AnnualFee", Text = "Annual Fee" },
                new ColumnOptionVM { Value = "RenewalDate", Text = "Renewal Date" },
                new ColumnOptionVM { Value = "DateJoined", Text = "Date Joined" },
                new ColumnOptionVM { Value = "DiscountParticipant", Text = "Discount Participant" },
                new ColumnOptionVM { Value = "CancellationReason", Text = "Cancellation Reason" },
                new ColumnOptionVM { Value = "DiscountTitle", Text = "Discount Title" },
                new ColumnOptionVM { Value = "DiscountIsActive", Text = "Discount Active" },
                new ColumnOptionVM { Value = "DiscountStartDate", Text = "Discount Start Date" },
                new ColumnOptionVM { Value = "DiscountEndDate", Text = "Discount End Date" },
                new ColumnOptionVM { Value = "MemberCount", Text = "Member Count" },
                new ColumnOptionVM { Value = "RevenueTotal", Text = "Revenue Total" },
                new ColumnOptionVM { Value = "MetricName", Text = "Metric" },
                new ColumnOptionVM { Value = "PeriodLabel", Text = "Period" },
                new ColumnOptionVM { Value = "Year1", Text = "Year 1" },
                new ColumnOptionVM { Value = "Year2", Text = "Year 2" },
                new ColumnOptionVM { Value = "Year1Value", Text = "Year 1 Value" },
                new ColumnOptionVM { Value = "Year2Value", Text = "Year 2 Value" },
                new ColumnOptionVM { Value = "DifferenceValue", Text = "Difference" }
            };
        }

        private void SyncColumnChecks(ReportBuilderVM vm)
        {
            foreach (var option in vm.ColumnOptions)
            {
                option.IsChecked = vm.SelectedColumns.Contains(option.Value);
            }
        }

        private List<string> GetDefaultColumns(string reportType)
        {
            return reportType switch
            {
                "Renewals" => new() { "BusinessName", "ContactName", "City", "Status", "MembershipType", "AnnualFee", "RenewalDate" },
                "Cancelled" => new() { "BusinessName", "ContactName", "City", "Status", "CancellationReason", "AnnualFee", "RenewalDate" },
                "Discounts" => new() { "BusinessName", "DiscountTitle", "DiscountIsActive", "DiscountStartDate", "DiscountEndDate", "ContactName", "Email" },
                "DiscountParticipation" => new() { "BusinessName", "City", "Status", "DiscountParticipant", "DiscountTitle", "DiscountIsActive" },
                "RevenueByType" => new() { "MembershipType", "MemberCount", "RevenueTotal" },
                "CategoryBreakdown" => new() { "Category", "MemberCount" },
                "SubCategoryBreakdown" => new() { "Category", "SubCategory", "MemberCount" },
                "YearOverYear" => new() { "MetricName", "PeriodLabel", "Year1Value", "Year2Value", "DifferenceValue" },
                _ => new() { "BusinessName", "ContactName", "Email", "Phone", "City", "Status", "MembershipType", "AnnualFee", "RenewalDate" }
            };
        }

        private async Task<List<ReportRowVM>> BuildRows(ReportBuilderVM vm)
        {
            return vm.ReportType switch
            {
                "Renewals" => await BuildRenewalRows(vm),
                "Cancelled" => await BuildCancelledRows(vm),
                "Discounts" => await BuildDiscountRows(vm),
                "DiscountParticipation" => await BuildDiscountParticipationRows(vm),
                "RevenueByType" => await BuildRevenueByTypeRows(vm),
                "CategoryBreakdown" => await BuildCategoryBreakdownRows(vm),
                "SubCategoryBreakdown" => await BuildSubCategoryBreakdownRows(vm),
                "YearOverYear" => await BuildYearOverYearRows(vm),
                _ => await BuildMemberRows(vm)
            };
        }

        private async Task<List<ReportRowVM>> BuildMemberRows(ReportBuilderVM vm)
        {
            var query = _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.CancellationReason)
                .Include(m => m.Contacts)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc!.MembershipCategory)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(vm.SearchString))
            {
                string ss = vm.SearchString.Trim().ToUpper();
                query = query.Where(m => m.BusinessName.ToUpper().Contains(ss));
            }

            if (vm.MembershipStatusID.HasValue)
                query = query.Where(m => m.MembershipStatusID == vm.MembershipStatusID.Value);

            if (vm.MembershipTypeID.HasValue)
                query = query.Where(m => m.MembershipTypeID == vm.MembershipTypeID.Value);

            if (!string.IsNullOrWhiteSpace(vm.City))
                query = query.Where(m => m.City == vm.City);

            if (vm.MembershipCategoryID.HasValue)
                query = query.Where(m => m.MemberClassifications.Any(mc => mc.MembershipSubCategory!.MembershipCategoryID == vm.MembershipCategoryID.Value));

            if (vm.MembershipSubCategoryID.HasValue)
                query = query.Where(m => m.MemberClassifications.Any(mc => mc.MembershipSubCategoryID == vm.MembershipSubCategoryID.Value));

            if (vm.DiscountParticipantOnly)
                query = query.Where(m => m.IsDiscountParticipant);

            if (vm.FromDate.HasValue)
                query = query.Where(m => m.DateJoined >= vm.FromDate.Value);

            if (vm.ToDate.HasValue)
                query = query.Where(m => m.DateJoined <= vm.ToDate.Value);

            var members = await query.OrderBy(m => m.BusinessName).ToListAsync();
            return members.Select(MapMemberRow).ToList();
        }

        private async Task<List<ReportRowVM>> BuildRenewalRows(ReportBuilderVM vm)
        {
            var query = _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.Contacts)
                .AsNoTracking()
                .AsQueryable();

            if (vm.MembershipStatusID.HasValue)
                query = query.Where(m => m.MembershipStatusID == vm.MembershipStatusID.Value);

            if (vm.MembershipTypeID.HasValue)
                query = query.Where(m => m.MembershipTypeID == vm.MembershipTypeID.Value);

            if (!string.IsNullOrWhiteSpace(vm.City))
                query = query.Where(m => m.City == vm.City);

            if (vm.RenewalWindowDays.HasValue)
            {
                var today = DateTime.Today;
                var target = today.AddDays(vm.RenewalWindowDays.Value);
                query = query.Where(m => m.RenewalDate >= today && m.RenewalDate <= target);
            }
            else
            {
                if (vm.FromDate.HasValue)
                    query = query.Where(m => m.RenewalDate >= vm.FromDate.Value);

                if (vm.ToDate.HasValue)
                    query = query.Where(m => m.RenewalDate <= vm.ToDate.Value);
            }

            var members = await query.OrderBy(m => m.RenewalDate).ThenBy(m => m.BusinessName).ToListAsync();
            return members.Select(MapMemberRow).ToList();
        }

        private async Task<List<ReportRowVM>> BuildCancelledRows(ReportBuilderVM vm)
        {
            int cancelledId = await _context.MembershipStatuses
                .Where(s => s.Name == "Cancelled")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var query = _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.CancellationReason)
                .Include(m => m.Contacts)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID == cancelledId);

            if (vm.CancellationReasonID.HasValue)
                query = query.Where(m => m.CancellationReasonID == vm.CancellationReasonID.Value);

            if (!string.IsNullOrWhiteSpace(vm.City))
                query = query.Where(m => m.City == vm.City);

            if (vm.FromDate.HasValue)
                query = query.Where(m => m.RenewalDate >= vm.FromDate.Value);

            if (vm.ToDate.HasValue)
                query = query.Where(m => m.RenewalDate <= vm.ToDate.Value);

            var members = await query.OrderBy(m => m.BusinessName).ToListAsync();
            return members.Select(MapMemberRow).ToList();
        }

        private async Task<List<ReportRowVM>> BuildDiscountRows(ReportBuilderVM vm)
        {
            var query = _context.DiscountOffers
                .Include(d => d.OfferingMember)
                    .ThenInclude(m => m!.Contacts)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(vm.SearchString))
            {
                string ss = vm.SearchString.Trim().ToUpper();
                query = query.Where(d =>
                    d.Title.ToUpper().Contains(ss) ||
                    d.Description.ToUpper().Contains(ss) ||
                    d.OfferingMember!.BusinessName.ToUpper().Contains(ss));
            }

            if (vm.MemberID.HasValue)
                query = query.Where(d => d.OfferingMemberID == vm.MemberID.Value);

            if (vm.ActiveDiscountsOnly)
                query = query.Where(d => d.IsActive);

            if (vm.FromDate.HasValue)
                query = query.Where(d => d.StartDate >= vm.FromDate.Value);

            if (vm.ToDate.HasValue)
                query = query.Where(d => d.StartDate <= vm.ToDate.Value);

            var discounts = await query.OrderBy(d => d.OfferingMember!.BusinessName).ThenBy(d => d.Title).ToListAsync();

            return discounts.Select(d =>
            {
                var primary = d.OfferingMember?.Contacts?.OrderBy(c => c.ID).FirstOrDefault();

                return new ReportRowVM
                {
                    BusinessName = d.OfferingMember?.BusinessName ?? "",
                    ContactName = primary == null ? "" : $"{primary.FirstName} {primary.LastName}".Trim(),
                    Email = primary?.Email ?? "",
                    Phone = primary?.Phone ?? "",
                    City = d.OfferingMember?.City ?? "",
                    DiscountTitle = d.Title,
                    DiscountIsActive = d.IsActive,
                    DiscountStartDate = d.StartDate,
                    DiscountEndDate = d.EndDate
                };
            }).ToList();
        }

        private async Task<List<ReportRowVM>> BuildDiscountParticipationRows(ReportBuilderVM vm)
        {
            var members = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.Contacts)
                .Include(m => m.DiscountOffers)
                .AsNoTracking()
                .Where(m => m.IsDiscountParticipant)
                .Where(m => !vm.MembershipStatusID.HasValue || m.MembershipStatusID == vm.MembershipStatusID.Value)
                .Where(m => string.IsNullOrWhiteSpace(vm.City) || m.City == vm.City)
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            var rows = new List<ReportRowVM>();

            foreach (var m in members)
            {
                if (m.DiscountOffers != null && m.DiscountOffers.Any())
                {
                    foreach (var offer in m.DiscountOffers)
                    {
                        if (vm.ActiveDiscountsOnly && !offer.IsActive)
                            continue;

                        if (vm.FromDate.HasValue && offer.StartDate < vm.FromDate.Value)
                            continue;

                        if (vm.ToDate.HasValue && offer.StartDate > vm.ToDate.Value)
                            continue;

                        var primary = m.Contacts.OrderBy(c => c.ID).FirstOrDefault();

                        rows.Add(new ReportRowVM
                        {
                            BusinessName = m.BusinessName,
                            ContactName = primary == null ? "" : $"{primary.FirstName} {primary.LastName}".Trim(),
                            Email = primary?.Email ?? "",
                            Phone = primary?.Phone ?? "",
                            City = m.City,
                            Status = m.MembershipStatus?.Name ?? "",
                            DiscountParticipant = m.IsDiscountParticipant,
                            DiscountTitle = offer.Title,
                            DiscountIsActive = offer.IsActive,
                            DiscountStartDate = offer.StartDate,
                            DiscountEndDate = offer.EndDate
                        });
                    }
                }
                else
                {
                    var primary = m.Contacts.OrderBy(c => c.ID).FirstOrDefault();

                    rows.Add(new ReportRowVM
                    {
                        BusinessName = m.BusinessName,
                        ContactName = primary == null ? "" : $"{primary.FirstName} {primary.LastName}".Trim(),
                        Email = primary?.Email ?? "",
                        Phone = primary?.Phone ?? "",
                        City = m.City,
                        Status = m.MembershipStatus?.Name ?? "",
                        DiscountParticipant = m.IsDiscountParticipant
                    });
                }
            }

            return rows;
        }

        private async Task<List<ReportRowVM>> BuildRevenueByTypeRows(ReportBuilderVM vm)
        {
            var query = _context.Members
                .Include(m => m.MembershipType)
                .AsNoTracking()
                .AsQueryable();

            if (vm.MembershipTypeID.HasValue)
                query = query.Where(m => m.MembershipTypeID == vm.MembershipTypeID.Value);

            if (vm.FromDate.HasValue)
                query = query.Where(m => m.DateJoined >= vm.FromDate.Value);

            if (vm.ToDate.HasValue)
                query = query.Where(m => m.DateJoined <= vm.ToDate.Value);

            return await query
                .GroupBy(m => m.MembershipType != null ? m.MembershipType.Name : "Unassigned")
                .Select(g => new ReportRowVM
                {
                    MembershipType = g.Key,
                    MemberCount = g.Count(),
                    RevenueTotal = (decimal)g.Sum(x => x.AnnualFee)
                })
                .OrderByDescending(x => x.RevenueTotal)
                .ThenBy(x => x.MembershipType)
                .ToListAsync();
        }

        private async Task<List<ReportRowVM>> BuildCategoryBreakdownRows(ReportBuilderVM vm)
        {
            var query = _context.MemberClassifications
                .Include(mc => mc.Member)
                .Include(mc => mc.MembershipSubCategory)
                    .ThenInclude(sc => sc.MembershipCategory)
                .AsNoTracking()
                .AsQueryable();

            if (vm.FromDate.HasValue)
                query = query.Where(mc => mc.Member != null && mc.Member.DateJoined >= vm.FromDate.Value);

            if (vm.ToDate.HasValue)
                query = query.Where(mc => mc.Member != null && mc.Member.DateJoined <= vm.ToDate.Value);

            if (vm.MembershipCategoryID.HasValue)
                query = query.Where(mc => mc.MembershipSubCategory.MembershipCategoryID == vm.MembershipCategoryID.Value);

            return await query
                .GroupBy(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                .Select(g => new ReportRowVM
                {
                    Category = g.Key,
                    MemberCount = g.Select(x => x.MemberID).Distinct().Count()
                })
                .OrderByDescending(x => x.MemberCount)
                .ThenBy(x => x.Category)
                .ToListAsync();
        }

        private async Task<List<ReportRowVM>> BuildSubCategoryBreakdownRows(ReportBuilderVM vm)
        {
            var query = _context.MemberClassifications
                .Include(mc => mc.Member)
                .Include(mc => mc.MembershipSubCategory)
                    .ThenInclude(sc => sc.MembershipCategory)
                .AsNoTracking()
                .AsQueryable();

            if (vm.FromDate.HasValue)
                query = query.Where(mc => mc.Member != null && mc.Member.DateJoined >= vm.FromDate.Value);

            if (vm.ToDate.HasValue)
                query = query.Where(mc => mc.Member != null && mc.Member.DateJoined <= vm.ToDate.Value);

            if (vm.MembershipCategoryID.HasValue)
                query = query.Where(mc => mc.MembershipSubCategory.MembershipCategoryID == vm.MembershipCategoryID.Value);

            if (vm.MembershipSubCategoryID.HasValue)
                query = query.Where(mc => mc.MembershipSubCategoryID == vm.MembershipSubCategoryID.Value);

            return await query
                .GroupBy(mc => new
                {
                    CategoryName = mc.MembershipSubCategory.MembershipCategory.Name,
                    SubCategoryName = mc.MembershipSubCategory.Name
                })
                .Select(g => new ReportRowVM
                {
                    Category = g.Key.CategoryName,
                    SubCategory = g.Key.SubCategoryName,
                    MemberCount = g.Select(x => x.MemberID).Distinct().Count()
                })
                .OrderBy(x => x.Category)
                .ThenByDescending(x => x.MemberCount)
                .ThenBy(x => x.SubCategory)
                .ToListAsync();
        }

        private async Task<List<ReportRowVM>> BuildYearOverYearRows(ReportBuilderVM vm)
        {
            int year1 = vm.CompareYear1 ?? DateTime.Today.Year - 1;
            int year2 = vm.CompareYear2 ?? DateTime.Today.Year;
            string metric = vm.ComparisonMetric ?? "MembersJoined";
            string mode = vm.CompareMode ?? "AnnualSummary";

            if (mode == "MonthlyComparison")
            {
                var rows = new List<ReportRowVM>();

                for (int month = 1; month <= 12; month++)
                {
                    decimal y1 = await GetYearOverYearMetricValue(metric, year1, month);
                    decimal y2 = await GetYearOverYearMetricValue(metric, year2, month);

                    rows.Add(new ReportRowVM
                    {
                        MetricName = GetMetricDisplayName(metric),
                        PeriodLabel = new DateTime(2000, month, 1).ToString("MMMM"),
                        Year1 = year1,
                        Year2 = year2,
                        Year1Value = y1,
                        Year2Value = y2,
                        DifferenceValue = y2 - y1
                    });
                }

                return rows;
            }
            else
            {
                decimal year1Value = await GetYearOverYearMetricValue(metric, year1, null);
                decimal year2Value = await GetYearOverYearMetricValue(metric, year2, null);

                return new List<ReportRowVM>
                {
                    new ReportRowVM
                    {
                        MetricName = GetMetricDisplayName(metric),
                        PeriodLabel = "Full Year",
                        Year1 = year1,
                        Year2 = year2,
                        Year1Value = year1Value,
                        Year2Value = year2Value,
                        DifferenceValue = year2Value - year1Value
                    }
                };
            }
        }

        private async Task<decimal> GetYearOverYearMetricValue(string metric, int year, int? month)
        {
            switch (metric)
            {
                case "MembersJoined":
                    return await _context.Members.CountAsync(m =>
                        m.DateJoined.Year == year &&
                        (!month.HasValue || m.DateJoined.Month == month.Value));

                case "RenewalRevenue":
                    return (decimal)(await _context.Members
                        .Where(m => m.RenewalDate.Year == year &&
                                    (!month.HasValue || m.RenewalDate.Month == month.Value))
                        .SumAsync(m => (double?)m.AnnualFee) ?? 0);

                case "CancelledMembers":
                    int cancelledId = await _context.MembershipStatuses
                        .Where(s => s.Name == "Cancelled")
                        .Select(s => s.ID)
                        .FirstOrDefaultAsync();

                    return await _context.Members.CountAsync(m =>
                        m.MembershipStatusID == cancelledId &&
                        m.RenewalDate.Year == year &&
                        (!month.HasValue || m.RenewalDate.Month == month.Value));

                case "DiscountOffersCreated":
                    return await _context.DiscountOffers.CountAsync(d =>
                        d.StartDate.Year == year &&
                        (!month.HasValue || d.StartDate.Month == month.Value));

                case "DiscountParticipants":
                    if (month.HasValue)
                    {
                        return await _context.Members.CountAsync(m =>
                            m.IsDiscountParticipant &&
                            m.DateJoined.Year == year &&
                            m.DateJoined.Month == month.Value);
                    }
                    return await _context.Members.CountAsync(m =>
                        m.IsDiscountParticipant &&
                        m.DateJoined.Year == year);

                default:
                    return 0;
            }
        }

        private string GetMetricDisplayName(string metric)
        {
            return metric switch
            {
                "MembersJoined" => "Members Joined",
                "RenewalRevenue" => "Renewal Revenue",
                "CancelledMembers" => "Cancelled Members",
                "DiscountOffersCreated" => "Discount Offers Created",
                "DiscountParticipants" => "Discount Participants",
                _ => metric
            };
        }

        private ReportRowVM MapMemberRow(Models.Member m)
        {
            var primary = m.Contacts.OrderBy(c => c.ID).FirstOrDefault();

            return new ReportRowVM
            {
                BusinessName = m.BusinessName,
                ContactName = primary == null ? "" : $"{primary.FirstName} {primary.LastName}".Trim(),
                Email = primary?.Email ?? "",
                Phone = primary?.Phone ?? "",
                City = m.City,
                Status = m.MembershipStatus?.Name ?? "",
                MembershipType = m.MembershipType?.Name ?? "",
                Category = m.MemberClassifications == null ? "" : string.Join(", ", m.MemberClassifications
                    .Where(mc => mc.MembershipSubCategory?.MembershipCategory != null)
                    .Select(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                    .Distinct()
                    .OrderBy(x => x)),
                SubCategory = m.MemberClassifications == null ? "" : string.Join(", ", m.MemberClassifications
                    .Where(mc => mc.MembershipSubCategory != null)
                    .Select(mc => mc.MembershipSubCategory!.Name)
                    .Distinct()
                    .OrderBy(x => x)),
                AnnualFee = (decimal)m.AnnualFee,
                RenewalDate = m.RenewalDate,
                DateJoined = m.DateJoined,
                DiscountParticipant = m.IsDiscountParticipant,
                CancellationReason = m.CancellationReason?.Reason ?? ""
            };
        }

        private void SetReportMeta(ReportBuilderVM vm)
        {
            vm.ReportTitle = vm.ReportType switch
            {
                "Renewals" => "Renewals Report",
                "Cancelled" => "Cancelled Members Report",
                "Discounts" => "Discounts Report",
                "DiscountParticipation" => "Discount Participation Summary",
                "RevenueByType" => "Revenue by Membership Type",
                "CategoryBreakdown" => "Category Breakdown",
                "SubCategoryBreakdown" => "Subcategory Breakdown",
                "YearOverYear" => "Year over Year Report",
                _ => "Members Report"
            };

            vm.GeneratedOnText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            vm.AppliedFilters = BuildAppliedFilters(vm);
        }

        private List<string> BuildAppliedFilters(ReportBuilderVM vm)
        {
            var filters = new List<string>();

            if (!string.IsNullOrWhiteSpace(vm.SearchString))
                filters.Add($"Search: {vm.SearchString}");

            if (vm.MembershipStatusID.HasValue)
                filters.Add($"Status ID: {vm.MembershipStatusID}");

            if (vm.MembershipCategoryID.HasValue)
                filters.Add($"Category ID: {vm.MembershipCategoryID}");

            if (vm.MembershipSubCategoryID.HasValue)
                filters.Add($"Subcategory ID: {vm.MembershipSubCategoryID}");

            if (vm.MembershipTypeID.HasValue)
                filters.Add($"Membership Type ID: {vm.MembershipTypeID}");

            if (vm.CancellationReasonID.HasValue)
                filters.Add($"Cancellation Reason ID: {vm.CancellationReasonID}");

            if (vm.MemberID.HasValue)
                filters.Add($"Business ID: {vm.MemberID}");

            if (!string.IsNullOrWhiteSpace(vm.City))
                filters.Add($"City: {vm.City}");

            if (vm.DiscountParticipantOnly)
                filters.Add("Discount Participant Only");

            if (vm.ActiveDiscountsOnly)
                filters.Add("Active Discounts Only");

            if (vm.RenewalWindowDays.HasValue)
                filters.Add($"Due in Next {vm.RenewalWindowDays} Days");

            if (vm.FromDate.HasValue)
                filters.Add($"From Date: {vm.FromDate:yyyy-MM-dd}");

            if (vm.ToDate.HasValue)
                filters.Add($"To Date: {vm.ToDate:yyyy-MM-dd}");

            if (vm.ReportType == "YearOverYear")
            {
                if (!string.IsNullOrWhiteSpace(vm.ComparisonMetric))
                    filters.Add($"Comparison Metric: {GetMetricDisplayName(vm.ComparisonMetric)}");

                if (vm.CompareYear1.HasValue)
                    filters.Add($"Year 1: {vm.CompareYear1}");

                if (vm.CompareYear2.HasValue)
                    filters.Add($"Year 2: {vm.CompareYear2}");

                if (!string.IsNullOrWhiteSpace(vm.CompareMode))
                    filters.Add($"Compare Mode: {(vm.CompareMode == "MonthlyComparison" ? "Monthly Comparison" : "Annual Summary")}");

                if (!string.IsNullOrWhiteSpace(vm.YearOverYearViewType))
                    filters.Add($"View Type: {vm.YearOverYearViewType}");
            }

            return filters;
        }

        private string GetColumnHeading(string column)
        {
            return column switch
            {
                "BusinessName" => "Business Name",
                "ContactName" => "Contact Name",
                "Email" => "Email",
                "Phone" => "Phone",
                "City" => "City",
                "Status" => "Status",
                "MembershipType" => "Membership Type",
                "Category" => "Category",
                "SubCategory" => "Subcategory",
                "AnnualFee" => "Annual Fee",
                "RenewalDate" => "Renewal Date",
                "DateJoined" => "Date Joined",
                "DiscountParticipant" => "Discount Participant",
                "CancellationReason" => "Cancellation Reason",
                "DiscountTitle" => "Discount Title",
                "DiscountIsActive" => "Discount Active",
                "DiscountStartDate" => "Discount Start Date",
                "DiscountEndDate" => "Discount End Date",
                "MemberCount" => "Member Count",
                "RevenueTotal" => "Revenue Total",
                "MetricName" => "Metric",
                "PeriodLabel" => "Period",
                "Year1" => "Year 1",
                "Year2" => "Year 2",
                "Year1Value" => "Year 1 Value",
                "Year2Value" => "Year 2 Value",
                "DifferenceValue" => "Difference",
                _ => column
            };
        }

        private string BuildCsvRow(ReportRowVM row, List<string> selectedColumns)
        {
            var values = new List<string>();

            foreach (var col in selectedColumns)
            {
                values.Add(col switch
                {
                    "BusinessName" => Escape(row.BusinessName),
                    "ContactName" => Escape(row.ContactName),
                    "Email" => Escape(row.Email),
                    "Phone" => Escape(row.Phone),
                    "City" => Escape(row.City),
                    "Status" => Escape(row.Status),
                    "MembershipType" => Escape(row.MembershipType),
                    "Category" => Escape(row.Category),
                    "SubCategory" => Escape(row.SubCategory),
                    "AnnualFee" => row.AnnualFee.ToString(),
                    "RenewalDate" => row.RenewalDate?.ToString("yyyy-MM-dd") ?? "",
                    "DateJoined" => row.DateJoined?.ToString("yyyy-MM-dd") ?? "",
                    "DiscountParticipant" => row.DiscountParticipant ? "Yes" : "No",
                    "CancellationReason" => Escape(row.CancellationReason),
                    "DiscountTitle" => Escape(row.DiscountTitle),
                    "DiscountIsActive" => row.DiscountIsActive ? "Yes" : "No",
                    "DiscountStartDate" => row.DiscountStartDate?.ToString("yyyy-MM-dd") ?? "",
                    "DiscountEndDate" => row.DiscountEndDate?.ToString("yyyy-MM-dd") ?? "",
                    "MemberCount" => row.MemberCount.ToString(),
                    "RevenueTotal" => row.RevenueTotal.ToString(),
                    "MetricName" => Escape(row.MetricName),
                    "PeriodLabel" => Escape(row.PeriodLabel),
                    "Year1" => row.Year1?.ToString() ?? "",
                    "Year2" => row.Year2?.ToString() ?? "",
                    "Year1Value" => row.Year1Value.ToString(),
                    "Year2Value" => row.Year2Value.ToString(),
                    "DifferenceValue" => row.DifferenceValue.ToString(),
                    _ => ""
                });
            }

            return string.Join(",", values);
        }

        private string Escape(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}