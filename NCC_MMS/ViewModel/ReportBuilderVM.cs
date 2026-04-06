using Microsoft.AspNetCore.Mvc.Rendering;

namespace NCC_MMS.ViewModels
{
    public class ReportBuilderVM
    {
        public string ReportType { get; set; } = "Members";

        public string? SearchString { get; set; }

        public int? MembershipStatusID { get; set; }
        public int? MembershipCategoryID { get; set; }
        public int? MembershipSubCategoryID { get; set; }
        public int? MembershipTypeID { get; set; }
        public int? CancellationReasonID { get; set; }
        public int? MemberID { get; set; }

        public string? City { get; set; }

        public bool ActiveDiscountsOnly { get; set; }
        public bool DiscountParticipantOnly { get; set; }

        public int? RenewalWindowDays { get; set; }

        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public string? ComparisonMetric { get; set; }
        public int? CompareYear1 { get; set; }
        public int? CompareYear2 { get; set; }
        public string? CompareMode { get; set; } = "AnnualSummary";
        public string? YearOverYearViewType { get; set; } = "table";

        public List<string> SelectedColumns { get; set; } = new();
        public List<ReportRowVM> Rows { get; set; } = new();

        public int ResultCount { get; set; }
        public string ReportTitle { get; set; } = "";
        public string GeneratedOnText { get; set; } = "";
        public List<string> AppliedFilters { get; set; } = new();

        public SelectList? ReportTypeList { get; set; }
        public SelectList? StatusList { get; set; }
        public SelectList? CategoryList { get; set; }
        public SelectList? SubCategoryList { get; set; }
        public SelectList? MembershipTypeList { get; set; }
        public SelectList? CancellationReasonList { get; set; }
        public SelectList? MemberList { get; set; }
        public SelectList? CityList { get; set; }
        public SelectList? RenewalWindowList { get; set; }
        public SelectList? ComparisonMetricList { get; set; }
        public SelectList? CompareYear1List { get; set; }
        public SelectList? CompareYear2List { get; set; }
        public SelectList? CompareModeList { get; set; }
        public SelectList? YearOverYearViewTypeList { get; set; }

        public List<ColumnOptionVM> ColumnOptions { get; set; } = new();
    }

    public class ReportRowVM
    {
        public string BusinessName { get; set; } = "";
        public string ContactName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string City { get; set; } = "";
        public string Status { get; set; } = "";
        public string MembershipType { get; set; } = "";
        public string Category { get; set; } = "";
        public string SubCategory { get; set; } = "";
        public decimal AnnualFee { get; set; }
        public DateTime? RenewalDate { get; set; }
        public DateTime? DateJoined { get; set; }
        public bool DiscountParticipant { get; set; }
        public string CancellationReason { get; set; } = "";
        public string DiscountTitle { get; set; } = "";
        public bool DiscountIsActive { get; set; }
        public DateTime? DiscountStartDate { get; set; }
        public DateTime? DiscountEndDate { get; set; }

        public int MemberCount { get; set; }
        public decimal RevenueTotal { get; set; }

        public string MetricName { get; set; } = "";
        public int? Year1 { get; set; }
        public int? Year2 { get; set; }
        public decimal Year1Value { get; set; }
        public decimal Year2Value { get; set; }
        public decimal DifferenceValue { get; set; }

        public string PeriodLabel { get; set; } = "";
    }

    public class ColumnOptionVM
    {
        public string Value { get; set; } = "";
        public string Text { get; set; } = "";
        public bool IsChecked { get; set; }
    }
}