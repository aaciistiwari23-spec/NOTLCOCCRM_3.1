using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCC_MMS.Data;
using NCC_MMS.ViewModels;

namespace NCC_MMS.Controllers
{
    [Authorize(Policy = "StaffOnly")]
    public class HomeController : Controller
    {
        private readonly ChamberContext _context;

        public HomeController(ChamberContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            DateTime today = DateTime.Today;
            DateTime startOfMonth = new DateTime(today.Year, today.Month, 1);
            DateTime startOfYear = new DateTime(today.Year, 1, 1);
            DateTime end30 = today.AddDays(30);
            DateTime end60 = today.AddDays(60);
            DateTime end90 = today.AddDays(90);

            int activeId = await _context.MembershipStatuses
                .Where(s => s.Name == "Active")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int pendingId = await _context.MembershipStatuses
                .Where(s => s.Name == "Pending")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int expiredId = await _context.MembershipStatuses
                .Where(s => s.Name == "Expired")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int cancelledId = await _context.MembershipStatuses
                .Where(s => s.Name == "Cancelled")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            int archivedId = await _context.MembershipStatuses
                .Where(s => s.Name == "Archived")
                .Select(s => s.ID)
                .FirstOrDefaultAsync();

            var memberBaseQuery = _context.Members
                .Include(m => m.MembershipStatus)
                .Include(m => m.CancellationReason)
                .Include(m => m.Contacts)
                .AsNoTracking();

            var vm = new DashboardVM
            {
                TotalMembers = await memberBaseQuery.CountAsync(m => m.MembershipStatusID != archivedId),
                ActiveMembers = await memberBaseQuery.CountAsync(m => m.MembershipStatusID == activeId),
                PendingMembers = await memberBaseQuery.CountAsync(m => m.MembershipStatusID == pendingId),
                ExpiredMembers = await memberBaseQuery.CountAsync(m => m.MembershipStatusID == expiredId),
                CancelledMembers = await memberBaseQuery.CountAsync(m => m.MembershipStatusID == cancelledId),
                ArchivedMembers = await memberBaseQuery.CountAsync(m => m.MembershipStatusID == archivedId),

                NewMembersThisMonth = await memberBaseQuery.CountAsync(m => m.DateJoined >= startOfMonth),
                DiscountProviders = await memberBaseQuery.CountAsync(m => m.IsDiscountParticipant && m.MembershipStatusID != archivedId),
                ActiveDiscountOffers = await _context.DiscountOffers.CountAsync(d => d.IsActive),

                Renewals30Days = await memberBaseQuery.CountAsync(m =>
                    m.MembershipStatusID == activeId &&
                    m.RenewalDate >= today &&
                    m.RenewalDate <= end30),

                Renewals60Days = await memberBaseQuery.CountAsync(m =>
                    m.MembershipStatusID == activeId &&
                    m.RenewalDate >= today &&
                    m.RenewalDate <= end60),

                Renewals90Days = await memberBaseQuery.CountAsync(m =>
                    m.MembershipStatusID == activeId &&
                    m.RenewalDate >= today &&
                    m.RenewalDate <= end90),

                ActiveStatusID = activeId,
                PendingStatusID = pendingId,
                ExpiredStatusID = expiredId,
                CancelledStatusID = cancelledId,
                ArchivedStatusID = archivedId,

                RecentMembers = await memberBaseQuery
                    .Where(m => m.MembershipStatusID != archivedId)
                    .OrderByDescending(m => m.DateJoined)
                    .Take(5)
                    .ToListAsync(),

                UpcomingRenewalMembers = await memberBaseQuery
                    .Where(m => m.MembershipStatusID == activeId &&
                                m.RenewalDate >= today &&
                                m.RenewalDate <= end30)
                    .OrderBy(m => m.RenewalDate)
                    .Take(8)
                    .ToListAsync(),

                CancelledThisYearMembers = await memberBaseQuery
                    .Where(m => m.MembershipStatusID == cancelledId &&
                                ((m.UpdatedOn.HasValue && m.UpdatedOn.Value >= startOfYear) ||
                                 (m.LastUpdated.HasValue && m.LastUpdated.Value >= startOfYear)))
                    .OrderByDescending(m => m.UpdatedOn ?? m.LastUpdated)
                    .Take(8)
                    .ToListAsync(),

                RecentDiscountOffers = await _context.DiscountOffers
                    .Include(d => d.OfferingMember)
                    .AsNoTracking()
                    .OrderByDescending(d => d.CreatedOn ?? d.StartDate)
                    .Take(5)
                    .ToListAsync()
            };

            return View(vm);
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}