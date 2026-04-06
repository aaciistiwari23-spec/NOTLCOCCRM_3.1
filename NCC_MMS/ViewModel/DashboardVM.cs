using NCC_MMS.Models;

namespace NCC_MMS.ViewModels
{
    public class DashboardVM
    {
        public int TotalMembers { get; set; }
        public int ActiveMembers { get; set; }
        public int PendingMembers { get; set; }
        public int ExpiredMembers { get; set; }
        public int CancelledMembers { get; set; }
        public int ArchivedMembers { get; set; }

        public int NewMembersThisMonth { get; set; }
        public int DiscountProviders { get; set; }
        public int ActiveDiscountOffers { get; set; }

        public int Renewals30Days { get; set; }
        public int Renewals60Days { get; set; }
        public int Renewals90Days { get; set; }

        public int ActiveStatusID { get; set; }
        public int PendingStatusID { get; set; }
        public int ExpiredStatusID { get; set; }
        public int CancelledStatusID { get; set; }
        public int ArchivedStatusID { get; set; }

        public List<Member> RecentMembers { get; set; } = new();
        public List<Member> UpcomingRenewalMembers { get; set; } = new();
        public List<Member> CancelledThisYearMembers { get; set; } = new();
        public List<DiscountOffer> RecentDiscountOffers { get; set; } = new();
    }
}