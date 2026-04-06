using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.Models;
using NCC_MMS.ViewModels;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "StaffOnly")]
    public class ClassificationsController : Controller
    {
        private readonly ChamberContext _context;

        public ClassificationsController(ChamberContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _context.MembershipCategories
                .Include(c => c.MembershipSubCategories.OrderBy(sc => sc.Name))
                    .ThenInclude(sc => sc.MemberClassifications)
                .OrderBy(c => c.Name)
                .AsNoTracking()
                .ToListAsync();

            var vm = new ClassificationVM
            {
                Categories = categories
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(string name)
        {
            var vm = new ClassificationVM { CategoryName = name };
            return await AddCategory(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSubCategory(int membershipCategoryID, string name)
        {
            var vm = new ClassificationVM
            {
                MembershipCategoryID = membershipCategoryID,
                SubCategoryName = name
            };
            return await AddSubCategory(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(ClassificationVM vm)
        {
            if (string.IsNullOrWhiteSpace(vm.CategoryName))
            {
                TempData["Error"] = "Category name is required.";
                return RedirectToAction(nameof(Index));
            }

            string trimmedName = vm.CategoryName.Trim();

            bool exists = await _context.MembershipCategories
                .AnyAsync(c => c.Name.ToUpper() == trimmedName.ToUpper());

            if (exists)
            {
                TempData["Error"] = "Duplicate category detected. A category with this name already exists.";
                return RedirectToAction(nameof(Index));
            }

            _context.MembershipCategories.Add(new MembershipCategory { Name = trimmedName });

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Category added successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to add category right now.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Category name is required.";
                return RedirectToAction(nameof(Index));
            }

            var cat = await _context.MembershipCategories.FindAsync(id);
            if (cat == null)
            {
                TempData["Error"] = "Category not found.";
                return RedirectToAction(nameof(Index));
            }

            string trimmedName = name.Trim();

            bool exists = await _context.MembershipCategories
                .AnyAsync(c => c.ID != id && c.Name.ToUpper() == trimmedName.ToUpper());

            if (exists)
            {
                TempData["Error"] = "Duplicate category detected. A category with this name already exists.";
                return RedirectToAction(nameof(Index));
            }

            cat.Name = trimmedName;

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Category updated successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to update category right now.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var cat = await _context.MembershipCategories.FindAsync(id);
            if (cat == null) return RedirectToAction(nameof(Index));

            try
            {
                _context.MembershipCategories.Remove(cat);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Category deleted successfully.";
            }
            catch
            {
                TempData["Error"] = "Delete blocked. This category still has related subcategories.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSubCategory(ClassificationVM vm)
        {
            if (string.IsNullOrWhiteSpace(vm.SubCategoryName))
            {
                TempData["Error"] = "Subcategory name is required.";
                return RedirectToAction(nameof(Index));
            }

            var parentExists = await _context.MembershipCategories.AnyAsync(c => c.ID == vm.MembershipCategoryID);
            if (!parentExists)
            {
                TempData["Error"] = "Parent category not found.";
                return RedirectToAction(nameof(Index));
            }

            string trimmedName = vm.SubCategoryName.Trim();

            bool exists = await _context.MembershipSubCategories
                .AnyAsync(sc =>
                    sc.MembershipCategoryID == vm.MembershipCategoryID &&
                    sc.Name.ToUpper() == trimmedName.ToUpper());

            if (exists)
            {
                TempData["Error"] = "Duplicate subcategory detected in this category.";
                return RedirectToAction(nameof(Index));
            }

            _context.MembershipSubCategories.Add(new MembershipSubCategory
            {
                Name = trimmedName,
                MembershipCategoryID = vm.MembershipCategoryID
            });

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Subcategory added successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to add subcategory right now.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSubCategory(int id, string name, int membershipCategoryID)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Subcategory name is required.";
                return RedirectToAction(nameof(Index));
            }

            var sub = await _context.MembershipSubCategories.FindAsync(id);
            if (sub == null)
            {
                TempData["Error"] = "Subcategory not found.";
                return RedirectToAction(nameof(Index));
            }

            bool parentExists = await _context.MembershipCategories.AnyAsync(c => c.ID == membershipCategoryID);
            if (!parentExists)
            {
                TempData["Error"] = "Parent category not found.";
                return RedirectToAction(nameof(Index));
            }

            string trimmedName = name.Trim();

            bool exists = await _context.MembershipSubCategories
                .AnyAsync(sc =>
                    sc.ID != id &&
                    sc.MembershipCategoryID == membershipCategoryID &&
                    sc.Name.ToUpper() == trimmedName.ToUpper());

            if (exists)
            {
                TempData["Error"] = "Duplicate subcategory detected in this category.";
                return RedirectToAction(nameof(Index));
            }

            sub.Name = trimmedName;
            sub.MembershipCategoryID = membershipCategoryID;

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Subcategory updated successfully.";
            }
            catch
            {
                TempData["Error"] = "Unable to update subcategory right now.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSubCategory(int id)
        {
            var sub = await _context.MembershipSubCategories.FindAsync(id);
            if (sub == null) return RedirectToAction(nameof(Index));

            try
            {
                _context.MembershipSubCategories.Remove(sub);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Subcategory deleted successfully.";
            }
            catch
            {
                TempData["Error"] = "Delete blocked. This subcategory is assigned to members.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        public async Task<IActionResult> AddCategoryAJAX(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { message = "Category name is required." });

            string trimmedName = name.Trim();

            bool exists = await _context.MembershipCategories
                .AnyAsync(c => c.Name.ToUpper() == trimmedName.ToUpper());

            if (exists)
                return BadRequest(new { message = "A category with this name already exists." });

            var cat = new MembershipCategory { Name = trimmedName };
            _context.MembershipCategories.Add(cat);

            try
            {
                await _context.SaveChangesAsync();
                return Json(new { id = cat.ID, name = cat.Name });
            }
            catch
            {
                return StatusCode(500, new { message = "Error saving category." });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Sales,Manager")]
        public async Task<IActionResult> AddSubCategoryAJAX(string name, int categoryID)
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { message = "Subcategory name is required." });

            string trimmedName = name.Trim();

            bool parentExists = await _context.MembershipCategories.AnyAsync(c => c.ID == categoryID);
            if (!parentExists)
                return BadRequest(new { message = "Parent category not found." });

            bool exists = await _context.MembershipSubCategories
                .AnyAsync(sc =>
                    sc.MembershipCategoryID == categoryID &&
                    sc.Name.ToUpper() == trimmedName.ToUpper());

            if (exists)
                return BadRequest(new { message = "This subcategory already exists in the selected category." });

            var sub = new MembershipSubCategory
            {
                Name = trimmedName,
                MembershipCategoryID = categoryID
            };

            _context.MembershipSubCategories.Add(sub);

            try
            {
                await _context.SaveChangesAsync();
                var category = await _context.MembershipCategories.FindAsync(categoryID);
                return Json(new { id = sub.ID, name = sub.Name, categoryName = category?.Name });
            }
            catch
            {
                return StatusCode(500, new { message = "Error saving subcategory." });
            }
        }
    }
}