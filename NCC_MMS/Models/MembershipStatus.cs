using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class MembershipStatus
    {
        public int ID { get; set; }

        [Display(Name = "Membership Status")]
        [Required(ErrorMessage = "Status is required.")]
        public string Name { get; set; } = string.Empty;
        public ICollection<Member> Members { get; set; } = new HashSet<Member>();
    }
}
