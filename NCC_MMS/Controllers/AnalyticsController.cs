using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.ViewModels;
using System.Text;

namespace NCC_MMS.Controllers
{
    [Authorize(Roles = "Admin,Finance,Manager")]
    public class AnalyticsController : Controller
    {
        private readonly ChamberContext _context;

        public AnalyticsController(ChamberContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            DateTime? revenueTypeFromDate, DateTime? revenueTypeToDate,
            DateTime? discountAnalyticsFromDate, DateTime? discountAnalyticsToDate,
            DateTime? categoryBreakdownFromDate, DateTime? categoryBreakdownToDate,
            DateTime? cancellationReasonsFromDate, DateTime? cancellationReasonsToDate,
            DateTime? subCategoryBreakdownFromDate, DateTime? subCategoryBreakdownToDate)
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int activeId = await _context.MembershipStatuses
                .Where(s => s.Name == "Active")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int cancelledId = await _context.MembershipStatuses
                .Where(s => s.Name == "Cancelled")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var topMembersBase = _context.Members
                .Include(m => m.MembershipStatus)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID != archivedId);

            decimal revenueThisYear = (decimal)(await topMembersBase.SumAsync(m => (double?)m.AnnualFee) ?? 0);

            decimal activeRevenueThisYear = (decimal)(await topMembersBase
                .Where(m => m.MembershipStatusID == activeId)
                .SumAsync(m => (double?)m.AnnualFee) ?? 0);

            decimal cancelledRevenueThisYear = (decimal)(await topMembersBase
                .Where(m => m.MembershipStatusID == cancelledId)
                .SumAsync(m => (double?)m.AnnualFee) ?? 0);

            var revenueTypeBase = _context.Members
                .Include(m => m.MembershipType)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID != archivedId);

            if (revenueTypeFromDate.HasValue)
            {
                revenueTypeBase = revenueTypeBase.Where(m => m.DateJoined.Date >= revenueTypeFromDate.Value.Date);
            }

            if (revenueTypeToDate.HasValue)
            {
                revenueTypeBase = revenueTypeBase.Where(m => m.DateJoined.Date <= revenueTypeToDate.Value.Date);
            }

            var revenueByMembershipTypeRaw = await revenueTypeBase
                .GroupBy(m => m.MembershipType != null ? m.MembershipType.Name : "Unassigned")
                .Select(g => new RevenueByTypeVM
                {
                    MembershipTypeName = g.Key,
                    MemberCount = g.Count(),
                    TotalRevenue = (decimal)g.Sum(x => x.AnnualFee)
                })
                .ToListAsync();

            var revenueByMembershipType = revenueByMembershipTypeRaw
                .OrderByDescending(x => x.TotalRevenue)
                .ThenBy(x => x.MembershipTypeName)
                .ToList();

            var discountOffersBase = _context.DiscountOffers.AsNoTracking();

            if (discountAnalyticsFromDate.HasValue)
            {
                discountOffersBase = discountOffersBase.Where(d => d.StartDate.Date >= discountAnalyticsFromDate.Value.Date);
            }

            if (discountAnalyticsToDate.HasValue)
            {
                discountOffersBase = discountOffersBase.Where(d => d.StartDate.Date <= discountAnalyticsToDate.Value.Date);
            }

            var discountProvidersBase = _context.Members
                .AsNoTracking()
                .Where(m => m.IsDiscountParticipant && m.MembershipStatusID != archivedId);

            if (discountAnalyticsFromDate.HasValue)
            {
                discountProvidersBase = discountProvidersBase.Where(m => m.DateJoined.Date >= discountAnalyticsFromDate.Value.Date);
            }

            if (discountAnalyticsToDate.HasValue)
            {
                discountProvidersBase = discountProvidersBase.Where(m => m.DateJoined.Date <= discountAnalyticsToDate.Value.Date);
            }

            var totalProviders = await discountProvidersBase.CountAsync();
            var activeOffers = await discountOffersBase.CountAsync(d => d.IsActive);
            var inactiveOffers = await discountOffersBase.CountAsync(d => !d.IsActive);
            var membersLinkedToOffers = await discountOffersBase
                .Select(d => d.OfferingMemberID)
                .Distinct()
                .CountAsync();

            var categoryBreakdown = await _context.MemberClassifications
                .Include(mc => mc.Member)
                .Include(mc => mc.MembershipSubCategory)
                    .ThenInclude(sc => sc.MembershipCategory)
                .Where(mc => mc.Member != null && mc.Member.MembershipStatusID != archivedId)
                .Where(mc => !categoryBreakdownFromDate.HasValue || mc.Member!.DateJoined.Date >= categoryBreakdownFromDate.Value.Date)
                .Where(mc => !categoryBreakdownToDate.HasValue || mc.Member!.DateJoined.Date <= categoryBreakdownToDate.Value.Date)
                .GroupBy(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                .Select(g => new CategoryBreakdownVM
                {
                    CategoryName = g.Key,
                    MemberCount = g.Select(x => x.MemberID).Distinct().Count()
                })
                .OrderByDescending(x => x.MemberCount)
                .ThenBy(x => x.CategoryName)
                .ToListAsync();

            var cancellationReasons = await _context.Members
                .Include(m => m.CancellationReason)
                .Where(m => m.MembershipStatusID == cancelledId)
                .Where(m => !cancellationReasonsFromDate.HasValue || m.DateJoined.Date >= cancellationReasonsFromDate.Value.Date)
                .Where(m => !cancellationReasonsToDate.HasValue || m.DateJoined.Date <= cancellationReasonsToDate.Value.Date)
                .GroupBy(m => m.CancellationReason != null ? m.CancellationReason.Reason : "Not Specified")
                .Select(g => new CancellationReasonBreakdownVM
                {
                    Reason = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Reason)
                .ToListAsync();

            var subCategoryBreakdown = await _context.MemberClassifications
                .Include(mc => mc.Member)
                .Include(mc => mc.MembershipSubCategory)
                    .ThenInclude(sc => sc.MembershipCategory)
                .Where(mc => mc.Member != null && mc.Member.MembershipStatusID != archivedId)
                .Where(mc => !subCategoryBreakdownFromDate.HasValue || mc.Member!.DateJoined.Date >= subCategoryBreakdownFromDate.Value.Date)
                .Where(mc => !subCategoryBreakdownToDate.HasValue || mc.Member!.DateJoined.Date <= subCategoryBreakdownToDate.Value.Date)
                .GroupBy(mc => new
                {
                    CategoryName = mc.MembershipSubCategory.MembershipCategory.Name,
                    SubCategoryName = mc.MembershipSubCategory.Name
                })
                .Select(g => new SubCategoryBreakdownVM
                {
                    CategoryName = g.Key.CategoryName,
                    SubCategoryName = g.Key.SubCategoryName,
                    MemberCount = g.Select(x => x.MemberID).Distinct().Count()
                })
                .OrderBy(x => x.CategoryName)
                .ThenByDescending(x => x.MemberCount)
                .ThenBy(x => x.SubCategoryName)
                .ToListAsync();

            var vm = new AnalyticsVM
            {
                RevenueThisYear = revenueThisYear,
                ActiveRevenueThisYear = activeRevenueThisYear,
                CancelledRevenueThisYear = cancelledRevenueThisYear,

                RevenueTypeFromDate = revenueTypeFromDate,
                RevenueTypeToDate = revenueTypeToDate,

                DiscountAnalyticsFromDate = discountAnalyticsFromDate,
                DiscountAnalyticsToDate = discountAnalyticsToDate,

                CategoryBreakdownFromDate = categoryBreakdownFromDate,
                CategoryBreakdownToDate = categoryBreakdownToDate,

                CancellationReasonsFromDate = cancellationReasonsFromDate,
                CancellationReasonsToDate = cancellationReasonsToDate,

                SubCategoryBreakdownFromDate = subCategoryBreakdownFromDate,
                SubCategoryBreakdownToDate = subCategoryBreakdownToDate,

                RevenueByMembershipType = revenueByMembershipType,
                CategoryBreakdown = categoryBreakdown,
                SubCategoryBreakdown = subCategoryBreakdown,
                CancellationReasons = cancellationReasons,
                DiscountAnalytics = new DiscountAnalyticsVM
                {
                    TotalProviders = totalProviders,
                    ActiveOffers = activeOffers,
                    InactiveOffers = inactiveOffers,
                    MembersLinkedToOffers = membersLinkedToOffers
                }
            };

            return View(vm);
        }

        public async Task<IActionResult> ExportRevenueSummaryCsv()
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var members = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .Include(m => m.MemberClassifications)
                    .ThenInclude(mc => mc.MembershipSubCategory)
                        .ThenInclude(sc => sc.MembershipCategory)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID != archivedId)
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            decimal totalRevenue = members.Sum(m => (decimal)m.AnnualFee);
            decimal activeRevenue = members
                .Where(m => m.MembershipStatus?.Name == "Active")
                .Sum(m => (decimal)m.AnnualFee);
            decimal cancelledRevenue = members
                .Where(m => m.MembershipStatus?.Name == "Cancelled")
                .Sum(m => (decimal)m.AnnualFee);
            decimal otherRevenue = members
                .Where(m => m.MembershipStatus?.Name != "Active" && m.MembershipStatus?.Name != "Cancelled")
                .Sum(m => (decimal)m.AnnualFee);

            var sb = new StringBuilder();

            sb.AppendLine("Revenue Summary Report");
            sb.AppendLine($"Generated On,{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            sb.AppendLine("Business Name,Status,Membership Type,Annual Fee,Renewal Date,Date Joined,Categories,Subcategories");

            foreach (var member in members)
            {
                var categories = member.MemberClassifications?
                    .Where(mc => mc.MembershipSubCategory?.MembershipCategory != null)
                    .Select(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList() ?? new List<string>();

                var subCategories = member.MemberClassifications?
                    .Where(mc => mc.MembershipSubCategory != null)
                    .Select(mc => mc.MembershipSubCategory!.Name)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList() ?? new List<string>();

                sb.AppendLine(
                    $"{Escape(member.BusinessName)}," +
                    $"{Escape(member.MembershipStatus?.Name)}," +
                    $"{Escape(member.MembershipType?.Name)}," +
                    $"{member.AnnualFee}," +
                    $"{member.RenewalDate:yyyy-MM-dd}," +
                    $"{member.DateJoined:yyyy-MM-dd}," +
                    $"{Escape(string.Join(", ", categories))}," +
                    $"{Escape(string.Join(", ", subCategories))}");
            }

            sb.AppendLine();
            sb.AppendLine("Summary Totals");
            sb.AppendLine("Metric,Amount");
            sb.AppendLine($"Total Revenue,{totalRevenue}");
            sb.AppendLine($"Active Member Revenue,{activeRevenue}");
            sb.AppendLine($"Cancelled Member Revenue,{cancelledRevenue}");
            sb.AppendLine($"Other Member Revenue,{otherRevenue}");

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Revenue_Summary_Detailed_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportActiveRevenueCsv()
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int activeId = await _context.MembershipStatuses
                .Where(s => s.Name == "Active")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var memberList = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID != archivedId && m.MembershipStatusID == activeId)
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            decimal total = memberList.Sum(m => (decimal)m.AnnualFee);

            var sb = new StringBuilder();
            sb.AppendLine("Active Member Revenue Report");
            sb.AppendLine($"Generated On,{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("Business Name,Status,Membership Type,Annual Fee,Renewal Date,Date Joined");

            foreach (var member in memberList)
            {
                sb.AppendLine(
                    $"{Escape(member.BusinessName)}," +
                    $"{Escape(member.MembershipStatus?.Name)}," +
                    $"{Escape(member.MembershipType?.Name)}," +
                    $"{member.AnnualFee}," +
                    $"{member.RenewalDate:yyyy-MM-dd}," +
                    $"{member.DateJoined:yyyy-MM-dd}");
            }

            sb.AppendLine();
            sb.AppendLine("Summary Totals");
            sb.AppendLine("Metric,Amount");
            sb.AppendLine($"Active Member Revenue,{total}");

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Active_Revenue_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportCancelledRevenueCsv()
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int cancelledId = await _context.MembershipStatuses
                .Where(s => s.Name == "Cancelled")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var memberList = await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.MembershipType)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID != archivedId && m.MembershipStatusID == cancelledId)
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            decimal total = memberList.Sum(m => (decimal)m.AnnualFee);

            var sb = new StringBuilder();
            sb.AppendLine("Cancelled Member Revenue Report");
            sb.AppendLine($"Generated On,{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("Business Name,Status,Membership Type,Annual Fee,Renewal Date,Date Joined");

            foreach (var member in memberList)
            {
                sb.AppendLine(
                    $"{Escape(member.BusinessName)}," +
                    $"{Escape(member.MembershipStatus?.Name)}," +
                    $"{Escape(member.MembershipType?.Name)}," +
                    $"{member.AnnualFee}," +
                    $"{member.RenewalDate:yyyy-MM-dd}," +
                    $"{member.DateJoined:yyyy-MM-dd}");
            }

            sb.AppendLine();
            sb.AppendLine("Summary Totals");
            sb.AppendLine("Metric,Amount");
            sb.AppendLine($"Cancelled Member Revenue,{total}");

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Cancelled_Revenue_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportRevenueByMembershipTypeCsv(DateTime? revenueTypeFromDate, DateTime? revenueTypeToDate)
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var members = _context.Members
                .Include(m => m.MembershipType)
                .AsNoTracking()
                .Where(m => m.MembershipStatusID != archivedId);

            if (revenueTypeFromDate.HasValue)
            {
                members = members.Where(m => m.DateJoined.Date >= revenueTypeFromDate.Value.Date);
            }

            if (revenueTypeToDate.HasValue)
            {
                members = members.Where(m => m.DateJoined.Date <= revenueTypeToDate.Value.Date);
            }

            var rawData = await members
                .GroupBy(m => m.MembershipType != null ? m.MembershipType.Name : "Unassigned")
                .Select(g => new
                {
                    MembershipTypeName = g.Key,
                    MemberCount = g.Count(),
                    TotalRevenue = g.Sum(x => x.AnnualFee)
                })
                .ToListAsync();

            var groupedData = rawData
                .Select(x => new RevenueByTypeVM
                {
                    MembershipTypeName = x.MembershipTypeName,
                    MemberCount = x.MemberCount,
                    TotalRevenue = (decimal)x.TotalRevenue
                })
                .OrderByDescending(x => x.TotalRevenue)
                .ThenBy(x => x.MembershipTypeName)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("Membership Type,Member Count,Revenue");

            foreach (var item in groupedData)
            {
                sb.AppendLine(
                    $"{Escape(item.MembershipTypeName)}," +
                    $"{item.MemberCount}," +
                    $"{item.TotalRevenue}");
            }

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Revenue_By_Membership_Type_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportDiscountAnalyticsCsv(DateTime? discountAnalyticsFromDate, DateTime? discountAnalyticsToDate)
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var discountOffers = _context.DiscountOffers.AsNoTracking();

            if (discountAnalyticsFromDate.HasValue)
            {
                discountOffers = discountOffers.Where(d => d.StartDate.Date >= discountAnalyticsFromDate.Value.Date);
            }

            if (discountAnalyticsToDate.HasValue)
            {
                discountOffers = discountOffers.Where(d => d.StartDate.Date <= discountAnalyticsToDate.Value.Date);
            }

            var providerBase = _context.Members
                .AsNoTracking()
                .Where(m => m.IsDiscountParticipant && m.MembershipStatusID != archivedId);

            if (discountAnalyticsFromDate.HasValue)
            {
                providerBase = providerBase.Where(m => m.DateJoined.Date >= discountAnalyticsFromDate.Value.Date);
            }

            if (discountAnalyticsToDate.HasValue)
            {
                providerBase = providerBase.Where(m => m.DateJoined.Date <= discountAnalyticsToDate.Value.Date);
            }

            var totalProviders = await providerBase.CountAsync();
            var activeOffers = await discountOffers.CountAsync(d => d.IsActive);
            var inactiveOffers = await discountOffers.CountAsync(d => !d.IsActive);
            var membersLinkedToOffers = await discountOffers
                .Select(d => d.OfferingMemberID)
                .Distinct()
                .CountAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Metric,Value");
            sb.AppendLine($"Providers,{totalProviders}");
            sb.AppendLine($"Members Linked To Offers,{membersLinkedToOffers}");
            sb.AppendLine($"Active Offers,{activeOffers}");
            sb.AppendLine($"Inactive Offers,{inactiveOffers}");

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Discount_Program_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportCategoryBreakdownCsv(DateTime? categoryBreakdownFromDate, DateTime? categoryBreakdownToDate)
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var rows = await _context.MemberClassifications
                .Include(mc => mc.Member)
                .Include(mc => mc.MembershipSubCategory)
                    .ThenInclude(sc => sc.MembershipCategory)
                .Where(mc => mc.Member != null && mc.Member.MembershipStatusID != archivedId)
                .Where(mc => !categoryBreakdownFromDate.HasValue || mc.Member!.DateJoined.Date >= categoryBreakdownFromDate.Value.Date)
                .Where(mc => !categoryBreakdownToDate.HasValue || mc.Member!.DateJoined.Date <= categoryBreakdownToDate.Value.Date)
                .GroupBy(mc => mc.MembershipSubCategory.MembershipCategory.Name)
                .Select(g => new CategoryBreakdownVM
                {
                    CategoryName = g.Key,
                    MemberCount = g.Select(x => x.MemberID).Distinct().Count()
                })
                .OrderByDescending(x => x.MemberCount)
                .ThenBy(x => x.CategoryName)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Category,Members");

            foreach (var row in rows)
            {
                sb.AppendLine($"{Escape(row.CategoryName)},{row.MemberCount}");
            }

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Category_Breakdown_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportCancellationReasonsCsv(DateTime? cancellationReasonsFromDate, DateTime? cancellationReasonsToDate)
        {
            int cancelledId = await _context.MembershipStatuses
                .Where(s => s.Name == "Cancelled")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var rows = await _context.Members
                .Include(m => m.CancellationReason)
                .Where(m => m.MembershipStatusID == cancelledId)
                .Where(m => !cancellationReasonsFromDate.HasValue || m.DateJoined.Date >= cancellationReasonsFromDate.Value.Date)
                .Where(m => !cancellationReasonsToDate.HasValue || m.DateJoined.Date <= cancellationReasonsToDate.Value.Date)
                .GroupBy(m => m.CancellationReason != null ? m.CancellationReason.Reason : "Not Specified")
                .Select(g => new CancellationReasonBreakdownVM
                {
                    Reason = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Reason)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Reason,Count");

            foreach (var row in rows)
            {
                sb.AppendLine($"{Escape(row.Reason)},{row.Count}");
            }

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Cancellation_Reasons_{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportSubCategoryBreakdownCsv(DateTime? subCategoryBreakdownFromDate, DateTime? subCategoryBreakdownToDate)
        {
            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var rows = await _context.MemberClassifications
                .Include(mc => mc.Member)
                .Include(mc => mc.MembershipSubCategory)
                    .ThenInclude(sc => sc.MembershipCategory)
                .Where(mc => mc.Member != null && mc.Member.MembershipStatusID != archivedId)
                .Where(mc => !subCategoryBreakdownFromDate.HasValue || mc.Member!.DateJoined.Date >= subCategoryBreakdownFromDate.Value.Date)
                .Where(mc => !subCategoryBreakdownToDate.HasValue || mc.Member!.DateJoined.Date <= subCategoryBreakdownToDate.Value.Date)
                .GroupBy(mc => new
                {
                    CategoryName = mc.MembershipSubCategory.MembershipCategory.Name,
                    SubCategoryName = mc.MembershipSubCategory.Name
                })
                .Select(g => new SubCategoryBreakdownVM
                {
                    CategoryName = g.Key.CategoryName,
                    SubCategoryName = g.Key.SubCategoryName,
                    MemberCount = g.Select(x => x.MemberID).Distinct().Count()
                })
                .OrderBy(x => x.CategoryName)
                .ThenByDescending(x => x.MemberCount)
                .ThenBy(x => x.SubCategoryName)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Category,Subcategory,Members");

            foreach (var row in rows)
            {
                sb.AppendLine($"{Escape(row.CategoryName)},{Escape(row.SubCategoryName)},{row.MemberCount}");
            }

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/csv",
                $"Analytics_Subcategory_Breakdown_{DateTime.Now:yyyyMMdd}.csv");
        }

        private string Escape(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}