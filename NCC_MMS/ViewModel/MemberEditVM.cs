using NCC_MMS.Models;
using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.ViewModels
{
    public class MemberEditVM : IValidatableObject
    {
        public int ID { get; set; }

        public byte[]? RowVersion { get; set; }

        [Required]
        [Display(Name = "Business Name")]
        public string BusinessName { get; set; } = "";

        [Required]
        [Display(Name = "Street Address")]
        public string StreetAddress { get; set; } = "";

        [Required]
        public string City { get; set; } = "";

        [Required]
        public string Province { get; set; } = "";

        [Required]
        [Display(Name = "Postal Code")]
        [RegularExpression(@"^[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d$", ErrorMessage = "Format: A1B 2C3")]
        public string? PostalCode { get; set; }

        [Display(Name = "# of Employees")]
        [Range(0, 100000)]
        public int EmployeeCount { get; set; }

        [Display(Name = "Annual Fee")]
        [Range(0, 10000)]
        public double AnnualFee { get; set; }

        [Display(Name = "Renewal Date")]
        [DataType(DataType.Date)]
        public DateTime RenewalDate { get; set; }

        [Display(Name = "Offers discounts to other Chamber members (Discount Program)")]
        public bool IsDiscountParticipant { get; set; }

        [Required]
        [Display(Name = "Status")]
        public int MembershipStatusID { get; set; }

        [Required]
        [Display(Name = "Membership Type")]
        public int MembershipTypeID { get; set; }

        [Display(Name = "Cancellation Reason")]
        public int? CancellationReasonID { get; set; }

        [Display(Name = "Website")]
        [Url(ErrorMessage = "Enter a valid URL (ex: https://example.com)")]
        public string? WebsiteUrl { get; set; }

        [Display(Name = "Instagram")]
        [Url(ErrorMessage = "Enter a valid URL")]
        public string? InstagramUrl { get; set; }

        [Display(Name = "Facebook")]
        [Url(ErrorMessage = "Enter a valid URL")]
        public string? FacebookUrl { get; set; }

        [Display(Name = "LinkedIn")]
        [Url(ErrorMessage = "Enter a valid URL")]
        public string? LinkedInUrl { get; set; }

        public int? ContactID { get; set; }

        [Required]
        [Display(Name = "First Name")]
        public string ContactFirstName { get; set; } = "";

        [Display(Name = "Middle Name")]
        public string? ContactMiddleName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string ContactLastName { get; set; } = "";

        [Required]
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Email")]
        public string ContactEmail { get; set; } = "";

        [Required]
        [Display(Name = "Phone (10 digits)")]
        [RegularExpression(@"^[2-9]\d{2}[2-9]\d{6}$", ErrorMessage = "Enter a valid 10-digit phone number.")]
        public string ContactPhone { get; set; } = "";

        [Display(Name = "Extension")]
        [StringLength(10, ErrorMessage = "Extension cannot be more than 10 characters.")]
        public string? ContactExtension { get; set; }

        [Display(Name = "Job Title")]
        public string? ContactJobTitle { get; set; }

        [Required]
        public List<int> SelectedSubCategoryIDs { get; set; } = new();

        [Display(Name = "Initial Note (optional)")]
        [StringLength(2000, ErrorMessage = "Note is too long (max 2000 characters).")]
        public string? InitialNote { get; set; }

        [Display(Name = "Add a new note (optional)")]
        [StringLength(2000, ErrorMessage = "Note is too long (max 2000 characters).")]
        public string? NewNote { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (SelectedSubCategoryIDs == null || SelectedSubCategoryIDs.Count == 0)
            {
                yield return new ValidationResult(
                    "Select at least one classification (subcategory).",
                    new[] { nameof(SelectedSubCategoryIDs) });
            }
        }

        public static MemberEditVM FromMember(Member m, Contact? primaryContact)
        {
            return new MemberEditVM
            {
                ID = m.ID,
                BusinessName = m.BusinessName,
                StreetAddress = m.StreetAddress,
                City = m.City,
                Province = m.Province,
                PostalCode = m.PostalCode,
                EmployeeCount = m.EmployeeCount,
                AnnualFee = m.AnnualFee,
                RenewalDate = m.RenewalDate,
                IsDiscountParticipant = m.IsDiscountParticipant,
                MembershipStatusID = m.MembershipStatusID,
                MembershipTypeID = m.MembershipTypeID,
                WebsiteUrl = m.WebsiteUrl,
                InstagramUrl = m.InstagramUrl,
                FacebookUrl = m.FacebookUrl,
                LinkedInUrl = m.LinkedInUrl,

                ContactID = primaryContact?.ID,
                ContactFirstName = primaryContact?.FirstName ?? "",
                ContactMiddleName = primaryContact?.MiddleName,
                ContactLastName = primaryContact?.LastName ?? "",
                ContactEmail = primaryContact?.Email ?? "",
                ContactPhone = primaryContact?.Phone ?? "",
                ContactExtension = primaryContact?.Extension,
                ContactJobTitle = primaryContact?.JobTitle,

                InitialNote = null,
                NewNote = null,

                RowVersion = m.RowVersion,
                CancellationReasonID = m.CancellationReasonID,
            };
        }
    }
}