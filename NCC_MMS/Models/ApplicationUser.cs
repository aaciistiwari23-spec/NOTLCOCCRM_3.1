using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(50)]
        [Display(Name = "First Name")]
        public string? FirstName { get; set; }

        [StringLength(50)]
        [Display(Name = "Last Name")]
        public string? LastName { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created On")]
        public DateTime CreatedOn { get; set; } = DateTime.Now;

        [Display(Name = "Requested Member ID")]
        public int? RequestedMemberID { get; set; }

        [Display(Name = "Display Name")]
        public string DisplayName
        {
            get
            {
                string first = FirstName?.Trim() ?? "";
                string last = LastName?.Trim() ?? "";
                string full = $"{first} {last}".Trim();
                return string.IsNullOrWhiteSpace(full)
                    ? (Email ?? UserName ?? "User")
                    : full;
            }
        }
    }
}