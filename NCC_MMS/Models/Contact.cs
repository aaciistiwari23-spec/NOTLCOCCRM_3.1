using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class Contact
    {
        public int ID { get; set; }

        [Display(Name = "Contact Name")]
        public string Summary
        {
            get
            {
                return FirstName
                    + (string.IsNullOrEmpty(MiddleName) ? " " :
                        (" " + (char?)MiddleName[0] + ". ").ToUpper())
                    + LastName;
            }
        }

        [Display(Name = "First Name")]
        [Required(ErrorMessage = "First Name is required.")]
        [StringLength(30, ErrorMessage = "First name cannot be more than 30 characters long.")]
        public string FirstName { get; set; } = "";

        [Display(Name = "Middle Name")]
        [StringLength(30, ErrorMessage = "Middle name cannot be more than 30 characters long.")]
        public string? MiddleName { get; set; } = "";

        [Display(Name = "Last Name")]
        [Required(ErrorMessage = "Last Name is required.")]
        [StringLength(50, ErrorMessage = "Last name cannot be more than 50 characters long.")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Email address is required.")]
        [DataType(DataType.EmailAddress)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^[2-9]\d{2}[2-9]\d{6}$", ErrorMessage = "Enter a valid 10-digit phone number.")]
        [DataType(DataType.PhoneNumber)]
        [StringLength(10)]
        public string Phone { get; set; } = string.Empty;

        [Display(Name = "Extension")]
        [StringLength(10, ErrorMessage = "Extension cannot be more than 10 characters long.")]
        public string? Extension { get; set; }

        public string PhoneFormatted
        {
            get
            {
                if (string.IsNullOrEmpty(Phone)) return "";

                string cleaned = new string(Phone.Where(char.IsDigit).ToArray());

                if (cleaned.Length == 10)
                {
                    return $"({cleaned.Substring(0, 3)}) {cleaned.Substring(3, 3)}-{cleaned.Substring(6)}";
                }

                return Phone;
            }
        }

        public string PhoneWithExtension
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Extension))
                {
                    return PhoneFormatted;
                }

                return $"{PhoneFormatted} ext. {Extension}";
            }
        }

        [Display(Name = "Job Title")]
        [StringLength(50)]
        public string? JobTitle { get; set; }

        public int MemberID { get; set; }
        public Member? Member { get; set; }
    }
}