using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.Models;
using NCC_MMS.ViewModels;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "MemberOnly")]
    public class MemberPortalController : Controller
    {
        private readonly ChamberContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MemberPortalController(ChamberContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<Models.Member?> GetCurrentPortalMemberAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return null;

            return await _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.Contacts)
                .AsNoTracking()
                .FirstOrDefaultAsync(m =>
                    m.IdentityUserId == user.Id &&
                    m.PortalAccessEnabled);
        }

        private async Task<int> GetActiveStatusIdAsync()
        {
            return await _context.MembershipStatuses
                .Where(s => s.Name == "Active")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();
        }

        private bool IsMemberActive(Models.Member member)
        {
            return string.Equals(member.MembershipStatus?.Name, "Active", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<IActionResult?> GuardActivePortalAccessAsync()
        {
            var member = await GetCurrentPortalMemberAsync();
            if (member == null)
                return RedirectToAction(nameof(NotLinked));

            if (!IsMemberActive(member))
                return RedirectToAction(nameof(Status));

            return null;
        }

        public async Task<IActionResult> Launch()
        {
            var member = await GetCurrentPortalMemberAsync();
            if (member == null)
            {
                return RedirectToAction(nameof(NotLinked));
            }

            if (!IsMemberActive(member))
            {
                return RedirectToAction(nameof(Status));
            }

            return RedirectToAction(nameof(Index));
        }

        public IActionResult NotLinked()
        {
            return View();
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        public async Task<IActionResult> Index()
        {
            var guard = await GuardActivePortalAccessAsync();
            if (guard != null) return guard;

            var member = await GetCurrentPortalMemberAsync();
            if (member == null) return RedirectToAction(nameof(NotLinked));

            int activeStatusId = await GetActiveStatusIdAsync();

            int activeDiscountCount = await _context.DiscountOffers
                .CountAsync(d => d.IsActive &&
                                 d.OfferingMember != null &&
                                 d.OfferingMember.MembershipStatusID == activeStatusId);

            int participatingBusinessCount = await _context.Members
                .CountAsync(m => m.IsDiscountParticipant && m.MembershipStatusID == activeStatusId);

            var vm = new MemberPortalHomeVM
            {
                MemberID = member.ID,
                BusinessName = member.BusinessName,
                StatusName = member.MembershipStatus?.Name ?? "",
                RenewalDate = member.RenewalDate,
                ActiveDiscountCount = activeDiscountCount,
                ParticipatingBusinessCount = participatingBusinessCount
            };

            return View(vm);
        }

        public async Task<IActionResult> MyCard()
        {
            var guard = await GuardActivePortalAccessAsync();
            if (guard != null) return guard;

            var member = await GetCurrentPortalMemberAsync();
            if (member == null) return RedirectToAction(nameof(NotLinked));

            var vm = new MemberPortalCardVM
            {
                MemberID = member.ID,
                BusinessName = member.BusinessName,
                StatusName = member.MembershipStatus?.Name ?? "",
                RenewalDate = member.RenewalDate
            };

            return View(vm);
        }

        public async Task<IActionResult> Discounts(
            string? searchString,
            int? categoryID,
            int? businessMemberID,
            string? promoCode,
            bool includeInactive = false,
            DateTime? startDateFrom = null,
            DateTime? startDateTo = null)
        {
            var guard = await GuardActivePortalAccessAsync();
            if (guard != null) return guard;

            var member = await GetCurrentPortalMemberAsync();
            if (member == null) return RedirectToAction(nameof(NotLinked));

            int activeStatusId = await GetActiveStatusIdAsync();

            var discountQuery = _context.DiscountOffers
                .Include(d => d.OfferingMember)
                    .ThenInclude(m => m!.Contacts)
                .Include(d => d.OfferingMember)
                    .ThenInclude(m => m!.MemberClassifications)
                        .ThenInclude(mc => mc.MembershipSubCategory)
                            .ThenInclude(sc => sc!.MembershipCategory)
                .AsNoTracking()
                .Where(d => d.OfferingMember != null &&
                            d.OfferingMember.MembershipStatusID == activeStatusId);

            if (!includeInactive)
            {
                discountQuery = discountQuery.Where(d => d.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string ss = searchString.Trim().ToUpper();
                discountQuery = discountQuery.Where(d =>
                    d.Title.ToUpper().Contains(ss) ||
                    d.Description.ToUpper().Contains(ss) ||
                    d.OfferingMember!.BusinessName.ToUpper().Contains(ss));
            }

            if (!string.IsNullOrWhiteSpace(promoCode))
            {
                string pc = promoCode.Trim().ToUpper();
                discountQuery = discountQuery.Where(d =>
                    d.PromoCode != null && d.PromoCode.ToUpper().Contains(pc));
            }

            if (businessMemberID.HasValue)
            {
                discountQuery = discountQuery.Where(d => d.OfferingMemberID == businessMemberID.Value);
            }

            if (categoryID.HasValue)
            {
                discountQuery = discountQuery.Where(d =>
                    d.OfferingMember!.MemberClassifications.Any(mc =>
                        mc.MembershipSubCategory!.MembershipCategoryID == categoryID.Value));
            }

            if (startDateFrom.HasValue)
            {
                discountQuery = discountQuery.Where(d => d.StartDate >= startDateFrom.Value);
            }

            if (startDateTo.HasValue)
            {
                discountQuery = discountQuery.Where(d => d.StartDate <= startDateTo.Value);
            }

            var discounts = await discountQuery
                .OrderBy(d => d.OfferingMember!.BusinessName)
                .ThenBy(d => d.Title)
                .ToListAsync();

            var discountCards = discounts.Select(d => new MemberPortalDiscountCardVM
            {
                DiscountID = d.ID,
                MemberID = member.ID,
                BusinessName = d.OfferingMember?.BusinessName ?? "",
                Title = d.Title,
                Description = d.Description,
                PromoCode = d.PromoCode,
                StartDate = d.StartDate,
                EndDate = d.EndDate,
                IsActive = d.IsActive,
                CategoryNames = d.OfferingMember == null ? "" : string.Join(", ",
                    d.OfferingMember.MemberClassifications
                        .Where(mc => mc.MembershipSubCategory?.MembershipCategory != null)
                        .Select(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                        .Distinct()
                        .OrderBy(x => x))
            }).ToList();

            var categories = await _context.MembershipCategories
                .OrderBy(c => c.Name)
                .ToListAsync();

            var businesses = await _context.Members
                .Where(m => m.IsDiscountParticipant && m.MembershipStatusID == activeStatusId)
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            var vm = new MemberPortalDiscountListVM
            {
                MemberID = member.ID,
                MemberBusinessName = member.BusinessName,
                SearchString = searchString,
                CategoryID = categoryID,
                BusinessMemberID = businessMemberID,
                PromoCode = promoCode,
                IncludeInactive = includeInactive,
                StartDateFrom = startDateFrom,
                StartDateTo = startDateTo,
                CategoryList = new SelectList(categories, "ID", "Name", categoryID),
                BusinessList = new SelectList(businesses, "ID", "BusinessName", businessMemberID),
                Discounts = discountCards
            };

            return View(vm);
        }

        public async Task<IActionResult> DiscountDetails(int id)
        {
            var guard = await GuardActivePortalAccessAsync();
            if (guard != null) return guard;

            var member = await GetCurrentPortalMemberAsync();
            if (member == null) return RedirectToAction(nameof(NotLinked));

            int activeStatusId = await GetActiveStatusIdAsync();

            var discount = await _context.DiscountOffers
                .Include(d => d.OfferingMember)
                    .ThenInclude(m => m!.Contacts)
                .Include(d => d.OfferingMember)
                    .ThenInclude(m => m!.MemberClassifications)
                        .ThenInclude(mc => mc.MembershipSubCategory)
                            .ThenInclude(sc => sc!.MembershipCategory)
                .AsNoTracking()
                .FirstOrDefaultAsync(d =>
                    d.ID == id &&
                    d.OfferingMember != null &&
                    d.OfferingMember.MembershipStatusID == activeStatusId);

            if (discount == null) return NotFound();

            var primary = discount.OfferingMember?.Contacts?.OrderBy(c => c.ID).FirstOrDefault();

            var vm = new MemberPortalDiscountDetailsVM
            {
                MemberID = member.ID,
                DiscountID = discount.ID,
                BusinessName = discount.OfferingMember?.BusinessName ?? "",
                BusinessWebsite = discount.OfferingMember?.WebsiteUrl,
                BusinessPhone = primary?.PhoneWithExtension,
                BusinessEmail = primary?.Email,
                Title = discount.Title,
                Description = discount.Description,
                PromoCode = discount.PromoCode,
                StartDate = discount.StartDate,
                EndDate = discount.EndDate,
                IsActive = discount.IsActive,
                Terms = discount.Terms,
                RedemptionUrl = discount.RedemptionUrl,
                CategoryNames = discount.OfferingMember == null ? "" : string.Join(", ",
                    discount.OfferingMember.MemberClassifications
                        .Where(mc => mc.MembershipSubCategory?.MembershipCategory != null)
                        .Select(mc => mc.MembershipSubCategory!.MembershipCategory!.Name)
                        .Distinct()
                        .OrderBy(x => x))
            };

            return View(vm);
        }

        public async Task<IActionResult> Businesses(string? searchString, string? city, bool activeOffersOnly = false)
        {
            var guard = await GuardActivePortalAccessAsync();
            if (guard != null) return guard;

            var member = await GetCurrentPortalMemberAsync();
            if (member == null) return RedirectToAction(nameof(NotLinked));

            int activeStatusId = await GetActiveStatusIdAsync();

            var businessQuery = _context.Members
                .Include(m => m.Contacts)
                .Include(m => m.DiscountOffers)
                .AsNoTracking()
                .Where(m => m.IsDiscountParticipant == true && m.MembershipStatusID == activeStatusId);

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string ss = searchString.Trim().ToUpper();
                businessQuery = businessQuery.Where(m => m.BusinessName.ToUpper().Contains(ss));
            }

            if (!string.IsNullOrWhiteSpace(city))
            {
                businessQuery = businessQuery.Where(m => m.City == city);
            }

            if (activeOffersOnly)
            {
                businessQuery = businessQuery.Where(m => m.DiscountOffers.Any(d => d.IsActive));
            }

            var businesses = await businessQuery
                .OrderBy(m => m.BusinessName)
                .ToListAsync();

            var cityList = await _context.Members
                .Where(m => m.IsDiscountParticipant && m.MembershipStatusID == activeStatusId)
                .Select(m => m.City)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var cards = businesses.Select(m =>
            {
                var primary = m.Contacts.OrderBy(c => c.ID).FirstOrDefault();

                return new MemberPortalBusinessCardVM
                {
                    BusinessMemberID = m.ID,
                    BusinessName = m.BusinessName,
                    City = m.City,
                    Phone = primary?.PhoneWithExtension,
                    Email = primary?.Email,
                    ActiveDiscountCount = m.DiscountOffers.Count(d => d.IsActive)
                };
            }).ToList();

            var vm = new MemberPortalBusinessVM
            {
                MemberID = member.ID,
                SearchString = searchString,
                City = city,
                ActiveOffersOnly = activeOffersOnly,
                CityList = new SelectList(cityList, city),
                Businesses = cards
            };

            return View(vm);
        }

        public async Task<IActionResult> Status()
        {
            var member = await GetCurrentPortalMemberAsync();
            if (member == null) return RedirectToAction(nameof(NotLinked));

            bool isActive = string.Equals(member.MembershipStatus?.Name, "Active", StringComparison.OrdinalIgnoreCase);

            var vm = new MemberPortalStatusVM
            {
                MemberID = member.ID,
                BusinessName = member.BusinessName,
                StatusName = member.MembershipStatus?.Name ?? "",
                RenewalDate = member.RenewalDate,
                IsActive = isActive,
                StatusMessage = isActive
                    ? "Your membership is currently active and eligible for chamber member discounts."
                    : "Your membership is not currently active. Please contact the Chamber to renew or confirm your status."
            };

            return View(vm);
        }

        public IActionResult Help()
        {
            var vm = new MemberPortalHelpVM
            {
                HelpItems = new List<MemberPortalHelpItemVM>
                {
                    new MemberPortalHelpItemVM
                    {
                        Title = "Browse Discounts",
                        Description = "Open Discounts to search offers by business, category, promo code, and date range.",
                        IconClass = "fa-solid fa-tags"
                    },
                    new MemberPortalHelpItemVM
                    {
                        Title = "Find Businesses",
                        Description = "Use Businesses to search participating members and quickly jump to their active offers.",
                        IconClass = "fa-solid fa-store"
                    },
                    new MemberPortalHelpItemVM
                    {
                        Title = "Show My Card",
                        Description = "Use My Card at checkout to confirm your chamber member status when redeeming participating offers.",
                        IconClass = "fa-solid fa-id-card"
                    },
                    new MemberPortalHelpItemVM
                    {
                        Title = "Check Membership Status",
                        Description = "Use Status to confirm if your membership is active and eligible for discounts.",
                        IconClass = "fa-solid fa-circle-check"
                    },
                    new MemberPortalHelpItemVM
                    {
                        Title = "Need More Help?",
                        Description = "If your account is not linked or you cannot access offers, please contact the Chamber for assistance.",
                        IconClass = "fa-solid fa-circle-info"
                    }
                }
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            return SignOut(
                new AuthenticationProperties { RedirectUri = Url.Content("~/") },
                IdentityConstants.ApplicationScheme);
        }
    }
}