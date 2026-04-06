namespace NCC_MMS.Models
{
    public class MemberClassification
    {
        public int ID { get; set; }

        public int MemberID { get; set; }
        public Member? Member { get; set; }

        public int MembershipSubCategoryID { get; set; }
        public MembershipSubCategory? MembershipSubCategory { get; set; }
    }
}