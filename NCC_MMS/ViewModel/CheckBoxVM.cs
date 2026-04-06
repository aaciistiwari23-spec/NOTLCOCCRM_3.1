namespace NCC_MMS.ViewModels
{
    public class CheckBoxVM
    {
        public int ID { get; set; }
        public string Name { get; set; } = ""; // e.g., "Winery"
        public string CategoryName { get; set; } = ""; // e.g., "Tourism" - used for grouping
        public int CategoryID { get; set; }
        public bool IsChecked { get; set; }
    }
}