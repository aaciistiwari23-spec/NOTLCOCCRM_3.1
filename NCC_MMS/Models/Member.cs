using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class Member : Auditable
    {
        public int ID { get; set; }

        [Timestamp]
        public byte[]? RowVersion { get; set; }

        [Required(ErrorMessage = "Business Name is required.")]
        [Display(Name = "Business Name")]
        public string BusinessName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Street Address is required.")]
        [Display(Name = "Street Address")]
        public string StreetAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Province is required.")]
        public string Province { get; set; } = string.Empty;

        [Required(ErrorMessage = "Postal Code is required")]
        [Display(Name = "Postal Code")]
        [RegularExpression(@"^[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d$", ErrorMessage = "Format: A1B 2C3")]
        public string? PostalCode { get; set; }

        [Display(Name = "# of Employees")]
        [Range(0, 100000, ErrorMessage = "Please enter a valid number of employees.")]
        public int EmployeeCount { get; set; }

        [Display(Name = "Annual Fee")]
        [Range(0, 10000)]
        public double AnnualFee { get; set; }

        [Required(ErrorMessage = "Renewal Date is required")]
        [Display(Name = "Renewal Date")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime RenewalDate { get; set; }

        [Display(Name = "In Discount Program")]
        public bool IsDiscountParticipant { get; set; }

        [Display(Name = "Website")]
        [Url]
        public string? WebsiteUrl { get; set; }

        [Display(Name = "Instagram")]
        [Url]
        public string? InstagramUrl { get; set; }

        [Display(Name = "Facebook")]
        [Url]
        public string? FacebookUrl { get; set; }

        [Display(Name = "LinkedIn")]
        [Url]
        public string? LinkedInUrl { get; set; }

        [Required(ErrorMessage = "Joining date is required")]
        [Display(Name = "Date Joined")]
        [DataType(DataType.Date)]
        public DateTime DateJoined { get; set; } = DateTime.Now;

        [Display(Name = "Last Updated")]
        [DataType(DataType.Date)]
        public DateTime? LastUpdated { get; set; }

        [Required(ErrorMessage = "Membership status is required.")]
        [Display(Name = "Status")]
        public int MembershipStatusID { get; set; }

        public MembershipStatus? MembershipStatus { get; set; }

        [Required(ErrorMessage = "Membership type is required.")]
        [Display(Name = "Membership Type")]
        public int MembershipTypeID { get; set; }
        public MembershipType? MembershipType { get; set; }

        [Display(Name = "Identity User")]
        public string? IdentityUserId { get; set; }

        [Display(Name = "Portal Access Enabled")]
        public bool PortalAccessEnabled { get; set; } = false;

        [Display(Name = "Discount Offers")]
        public ICollection<DiscountOffer> DiscountOffers { get; set; } = new HashSet<DiscountOffer>();

        [Display(Name = "Classifications")]
        public ICollection<MemberClassification> MemberClassifications { get; set; } = new HashSet<MemberClassification>();

        [Display(Name = "Cancellation Reason")]
        public int? CancellationReasonID { get; set; }
        public CancellationReason? CancellationReason { get; set; }

        public ICollection<Contact> Contacts { get; set; } = new HashSet<Contact>();
        public ICollection<MemberNote> Notes { get; set; } = new HashSet<MemberNote>();
    }
}