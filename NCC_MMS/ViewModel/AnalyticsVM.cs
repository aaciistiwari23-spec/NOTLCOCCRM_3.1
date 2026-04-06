namespace NCC_MMS.ViewModels
{
    public class AnalyticsVM
    {
        public decimal RevenueThisYear { get; set; }
        public decimal ActiveRevenueThisYear { get; set; }
        public decimal CancelledRevenueThisYear { get; set; }

        public DateTime? RevenueTypeFromDate { get; set; }
        public DateTime? RevenueTypeToDate { get; set; }

        public DateTime? DiscountAnalyticsFromDate { get; set; }
        public DateTime? DiscountAnalyticsToDate { get; set; }

        public DateTime? CategoryBreakdownFromDate { get; set; }
        public DateTime? CategoryBreakdownToDate { get; set; }

        public DateTime? CancellationReasonsFromDate { get; set; }
        public DateTime? CancellationReasonsToDate { get; set; }

        public DateTime? SubCategoryBreakdownFromDate { get; set; }
        public DateTime? SubCategoryBreakdownToDate { get; set; }

        public List<RevenueByTypeVM> RevenueByMembershipType { get; set; } = new();
        public List<CategoryBreakdownVM> CategoryBreakdown { get; set; } = new();
        public List<SubCategoryBreakdownVM> SubCategoryBreakdown { get; set; } = new();
        public List<CancellationReasonBreakdownVM> CancellationReasons { get; set; } = new();
        public DiscountAnalyticsVM DiscountAnalytics { get; set; } = new();
    }

    public class RevenueByTypeVM
    {
        public string MembershipTypeName { get; set; } = "";
        public int MemberCount { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class CategoryBreakdownVM
    {
        public string CategoryName { get; set; } = "";
        public int MemberCount { get; set; }
    }

    public class SubCategoryBreakdownVM
    {
        public string CategoryName { get; set; } = "";
        public string SubCategoryName { get; set; } = "";
        public int MemberCount { get; set; }
    }

    public class CancellationReasonBreakdownVM
    {
        public string Reason { get; set; } = "";
        public int Count { get; set; }
    }

    public class DiscountAnalyticsVM
    {
        public int TotalProviders { get; set; }
        public int ActiveOffers { get; set; }
        public int InactiveOffers { get; set; }
        public int MembersLinkedToOffers { get; set; }
    }
}