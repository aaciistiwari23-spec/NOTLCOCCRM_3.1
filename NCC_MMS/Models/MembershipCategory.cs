using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class MembershipCategory
    {
        public int ID { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [Display(Name = "Category")]
        public string Name { get; set; } = string.Empty;

        public ICollection<MembershipSubCategory> MembershipSubCategories { get; set; } = new HashSet<MembershipSubCategory>();
    }
}