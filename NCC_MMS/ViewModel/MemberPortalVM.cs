using Microsoft.AspNetCore.Mvc.Rendering;

namespace NCC_MMS.ViewModels
{
    public class MemberPortalHomeVM
    {
        public int MemberID { get; set; }
        public string BusinessName { get; set; } = "";
        public string StatusName { get; set; } = "";
        public DateTime RenewalDate { get; set; }
        public int ActiveDiscountCount { get; set; }
        public int ParticipatingBusinessCount { get; set; }
    }

    public class MemberPortalCardVM
    {
        public int MemberID { get; set; }
        public string BusinessName { get; set; } = "";
        public string StatusName { get; set; } = "";
        public DateTime RenewalDate { get; set; }
        public string ChamberLabel { get; set; } = "Niagara-on-the-Lake Chamber Member";
    }

    public class MemberPortalDiscountCardVM
    {
        public int DiscountID { get; set; }
        public int MemberID { get; set; }
        public string BusinessName { get; set; } = "";
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string? PromoCode { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public string CategoryNames { get; set; } = "";
    }

    public class MemberPortalDiscountListVM
    {
        public int MemberID { get; set; }
        public string MemberBusinessName { get; set; } = "";

        public string? SearchString { get; set; }
        public int? CategoryID { get; set; }
        public int? BusinessMemberID { get; set; }
        public string? PromoCode { get; set; }
        public bool IncludeInactive { get; set; }
        public DateTime? StartDateFrom { get; set; }
        public DateTime? StartDateTo { get; set; }

        public SelectList? CategoryList { get; set; }
        public SelectList? BusinessList { get; set; }

        public int ResultCount => Discounts.Count;
        public List<MemberPortalDiscountCardVM> Discounts { get; set; } = new();
    }

    public class MemberPortalDiscountDetailsVM
    {
        public int MemberID { get; set; }
        public int DiscountID { get; set; }
        public string BusinessName { get; set; } = "";
        public string? BusinessWebsite { get; set; }
        public string? BusinessPhone { get; set; }
        public string? BusinessEmail { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string? PromoCode { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public string? Terms { get; set; }
        public string? RedemptionUrl { get; set; }
        public string CategoryNames { get; set; } = "";
    }

    public class MemberPortalBusinessVM
    {
        public int MemberID { get; set; }
        public string? SearchString { get; set; }
        public string? City { get; set; }
        public bool ActiveOffersOnly { get; set; }

        public SelectList? CityList { get; set; }

        public int ResultCount => Businesses.Count;
        public List<MemberPortalBusinessCardVM> Businesses { get; set; } = new();
    }

    public class MemberPortalBusinessCardVM
    {
        public int BusinessMemberID { get; set; }
        public string BusinessName { get; set; } = "";
        public string City { get; set; } = "";
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public int ActiveDiscountCount { get; set; }
    }

    public class MemberPortalStatusVM
    {
        public int MemberID { get; set; }
        public string BusinessName { get; set; } = "";
        public string StatusName { get; set; } = "";
        public DateTime RenewalDate { get; set; }
        public bool IsActive { get; set; }
        public string StatusMessage { get; set; } = "";
    }

    public class MemberPortalHelpVM
    {
        public string PortalTitle { get; set; } = "NOTL Chamber Member Portal";
        public List<MemberPortalHelpItemVM> HelpItems { get; set; } = new();
    }

    public class MemberPortalHelpItemVM
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string IconClass { get; set; } = "fa-solid fa-circle-info";
    }
}