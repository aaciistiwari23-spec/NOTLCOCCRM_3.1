using NCC_MMS.Models;
using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.ViewModels
{
    public class ClassificationVM
    {
        public List<MembershipCategory> Categories { get; set; } = new();

        // Category form
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [Display(Name = "Category Name")]
        public string CategoryName { get; set; } = "";

        // Subcategory form
        public int SubCategoryID { get; set; }

        [Required(ErrorMessage = "Subcategory name is required.")]
        [Display(Name = "Subcategory Name")]
        public string SubCategoryName { get; set; } = "";

        [Required(ErrorMessage = "Parent category is required.")]
        [Display(Name = "Parent Category")]
        public int MembershipCategoryID { get; set; }
    }
}