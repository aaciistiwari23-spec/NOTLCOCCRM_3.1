namespace NCC_MMS.Models
{
    public static class SystemRoles
    {
        public const string Admin = "Admin";
        public const string Staff = "Staff";
        public const string Sales = "Sales";
        public const string Finance = "Finance";
        public const string Manager = "Manager";
        public const string Member = "Member";

        public static readonly string[] All =
        {
            Admin, Staff, Sales, Finance, Manager, Member
        };

        public static readonly string[] StaffRoles =
        {
            Admin, Staff, Sales, Finance, Manager
        };
    }
}