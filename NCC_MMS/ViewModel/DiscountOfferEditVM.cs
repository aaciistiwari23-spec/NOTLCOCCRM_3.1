using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.ViewModels
{
    public class DiscountOfferEditVM : IValidatableObject
    {
        public int ID { get; set; }

        public byte[]? RowVersion { get; set; }

        [Display(Name = "Offering Member")]
        [Range(1, int.MaxValue, ErrorMessage = "Select an offering member.")]
        public int OfferingMemberID { get; set; }

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = "";

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = "";

        [Display(Name = "Promo Code")]
        [StringLength(50)]
        public string? PromoCode { get; set; }

        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Terms / Restrictions")]
        [StringLength(1000)]
        public string? Terms { get; set; }

        [Display(Name = "Redemption Link")]
        [Url]
        public string? RedemptionUrl { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndDate.HasValue && EndDate.Value.Date < StartDate.Date)
            {
                yield return new ValidationResult(
                    "End Date cannot be before Start Date.",
                    new[] { nameof(EndDate) });
            }

            if (IsActive && EndDate.HasValue && EndDate.Value.Date < DateTime.Today)
            {
                yield return new ValidationResult(
                    "An expired discount cannot remain active. Uncheck Active or update the End Date.",
                    new[] { nameof(IsActive), nameof(EndDate) });
            }
        }
    }
}