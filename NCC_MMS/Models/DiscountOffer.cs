using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class DiscountOffer : Auditable
    {
        public int ID { get; set; }

        [Timestamp]
        public byte[]? RowVersion { get; set; }

        [Required]
        [Display(Name = "Offered By")]
        public int OfferingMemberID { get; set; }

        public Member? OfferingMember { get; set; }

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
    }
}