using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.ViewModels
{
    public class MemberUserMapVM
    {
        [Display(Name = "Member")]
        public int? MemberID { get; set; }

        [Display(Name = "Identity User")]
        public string? IdentityUserId { get; set; }

        [Display(Name = "Portal Access Enabled")]
        public bool PortalAccessEnabled { get; set; }

        public SelectList? MemberList { get; set; }
        public SelectList? UserList { get; set; }
        public List<MemberUserMapRowVM> ExistingMappings { get; set; } = new();
        public int PendingRequestCount => ExistingMappings.Count(r => r.PendingRequestEmail != null);
    }

    public class MemberUserMapRowVM
    {
        public int MemberID { get; set; }
        public string BusinessName { get; set; } = "";
        public string StatusName { get; set; } = "";
        public string? IdentityUserId { get; set; }
        public string? IdentityUserEmail { get; set; }
        public bool PortalAccessEnabled { get; set; }
        public string? PendingRequestEmail { get; set; }
        public string? PendingRequestUserId { get; set; }
        public DateTime? PendingRequestDate { get; set; }
    }
}