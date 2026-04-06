using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.ViewModels;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "StaffOnly")]
    public class HelpController : Controller
    {
        private readonly ChamberContext _context;

        public HelpController(ChamberContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var vm = new HelpPageVM
            {
                MembershipStatuses = await _context.MembershipStatuses
                    .OrderBy(s => s.Name)
                    .Select(s => s.Name)
                    .ToListAsync(),

                MembershipTypes = await _context.MembershipTypes
                    .OrderBy(t => t.Name)
                    .Select(t => t.Name)
                    .ToListAsync(),

                CategoryCount = await _context.MembershipCategories.CountAsync(),
                SubCategoryCount = await _context.MembershipSubCategories.CountAsync(),
                MemberCount = await _context.Members.CountAsync(),
                DiscountCount = await _context.DiscountOffers.CountAsync(),

                CsvColumns = new List<string>
                {
                    "BusinessName",
                    "FirstName",
                    "LastName",
                    "Email",
                    "Phone",
                    "Extension",
                    "JobTitle",
                    "Address",
                    "City",
                    "Province",
                    "PostalCode",
                    "Employees",
                    "MembershipType",
                    "Fee",
                    "Renewal",
                    "Status",
                    "DiscountProgram",
                    "Joined",
                    "Website",
                    "LinkedIn",
                    "Instagram",
                    "Facebook",
                    "Category",
                    "Subcategory"
                }
            };

            return View(vm);
        }

        public async Task<IActionResult> CsvGuide()
        {
            var vm = new HelpPageVM
            {
                CsvColumns = new List<string>
                {
                    "BusinessName",
                    "FirstName",
                    "LastName",
                    "Email",
                    "Phone",
                    "Extension",
                    "JobTitle",
                    "Address",
                    "City",
                    "Province",
                    "PostalCode",
                    "Employees",
                    "MembershipType",
                    "Fee",
                    "Renewal",
                    "Status",
                    "DiscountProgram",
                    "Joined",
                    "Website",
                    "LinkedIn",
                    "Instagram",
                    "Facebook",
                    "Category",
                    "Subcategory"
                },

                MembershipStatuses = await _context.MembershipStatuses
                    .OrderBy(s => s.Name)
                    .Select(s => s.Name)
                    .ToListAsync(),

                MembershipTypes = await _context.MembershipTypes
                    .OrderBy(t => t.Name)
                    .Select(t => t.Name)
                    .ToListAsync()
            };

            return View(vm);
        }
    }
}