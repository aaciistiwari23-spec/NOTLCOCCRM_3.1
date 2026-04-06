// Models/CancellationReason.cs
using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class CancellationReason
    {
        public int ID { get; set; }

        [Required]
        [Display(Name = "Reason for Cancellation")]
        public string Reason { get; set; } = string.Empty;

        // Navigation property back to Members
        public ICollection<Member> Members { get; set; } = new HashSet<Member>();
    }
}