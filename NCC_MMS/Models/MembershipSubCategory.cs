using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class MembershipSubCategory
    {
        public int ID { get; set; }

        [Required(ErrorMessage = "Subcategory name is required.")]
        [Display(Name = "Subcategory")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Parent Category")]
        public int MembershipCategoryID { get; set; }
        public MembershipCategory? MembershipCategory { get; set; }

        public ICollection<MemberClassification> MemberClassifications { get; set; } = new HashSet<MemberClassification>();
    }
}