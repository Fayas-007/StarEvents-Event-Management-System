using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEvents.data;
using StarEvents.Models;
using StarEvents.ViewModels;

namespace StarEvents.Controllers
{
    [Authorize(Roles = "EventOrganizer")]
    public class ReportsController : Controller
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            var organizerId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(organizerId))
                return Forbid();

            // Only include events that are not deleted
            var events = await _context.Events
                .Include(e => e.Tickets)
                .Where(e => e.OrganizerId == organizerId && !e.IsDeleted)
                .ToListAsync();

            var analyticsData = events
                .Select(e => new EventAnalyticsViewModel
                {
                    EventId = e.Id,
                    Title = e.Title,
                    TicketsSold = e.Tickets.Count,
                    Revenue = e.Tickets.Sum(t => t.Price),
                    Category = e.Category ?? "N/A"
                })
                .ToList();

            return View(analyticsData);
        }


        //  Show tickets for a specific event
        public async Task<IActionResult> Details(int id)
        {
            var organizerId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(organizerId))
                return Forbid();

            // Only include the event if it is not deleted
            var evnt = await _context.Events
                .Include(e => e.Tickets)
                    .ThenInclude(t => t.User)
                .Include(e => e.Tickets)
                    .ThenInclude(t => t.Seat)
                .FirstOrDefaultAsync(e => e.Id == id && e.OrganizerId == organizerId && !e.IsDeleted);

            if (evnt == null)
                return NotFound();

            return View(evnt);
        }

    }

}
