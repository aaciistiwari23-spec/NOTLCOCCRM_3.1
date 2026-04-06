using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace NCC_MMS.ViewModels
{
    public class RoleManagementVM
    {
        [Display(Name = "User")]
        public string? UserId { get; set; }

        [Display(Name = "Role")]
        public string? RoleName { get; set; }

        [Display(Name = "New Role Name")]
        public string? NewRoleName { get; set; }

        public SelectList? UserList { get; set; }
        public SelectList? RoleList { get; set; }

        public List<RoleManagementRowVM> ExistingUsers { get; set; } = new();
    }

    public class RoleManagementRowVM
    {
        public string UserId { get; set; } = "";
        public string Email { get; set; } = "";
        public List<string> Roles { get; set; } = new();
        public bool IsActive { get; set; }
    }
}