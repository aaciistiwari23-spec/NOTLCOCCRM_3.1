using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class MembershipType
    {
        public int ID { get; set; }

        [Required(ErrorMessage = "Membership Type is required.")]
        [Display(Name = "Membership Type")]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        public ICollection<Member> Members { get; set; } = new HashSet<Member>();
    }
}