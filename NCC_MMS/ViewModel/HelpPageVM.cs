namespace NCC_MMS.ViewModels
{
    public class HelpPageVM
    {
        public List<string> MembershipStatuses { get; set; } = new();
        public List<string> MembershipTypes { get; set; } = new();
        public List<string> CsvColumns { get; set; } = new();

        public int CategoryCount { get; set; }
        public int SubCategoryCount { get; set; }
        public int MemberCount { get; set; }
        public int DiscountCount { get; set; }
    }
}