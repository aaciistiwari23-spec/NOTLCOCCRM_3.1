using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.Models
{
    public class MemberNote
    {
        public int ID { get; set; }

        [Required(ErrorMessage = "Note content is required.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Note")]
        public string Content { get; set; } = "";

        [Display(Name = "Created On")]
        [DataType(DataType.Date)]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Foreign Key
        public int MemberID { get; set; }
        public Member? Member { get; set; }
    }
}