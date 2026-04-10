using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StarEvents.data;
using StarEvents.Models;

namespace StarEvents.Controllers
{
    // 🔹 Only users in the EventOrganizer role can access any action here
    [Authorize(Roles = "EventOrganizer")]
    public class PromotionsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Users> _userManager;

        public PromotionsController(AppDbContext context, UserManager<Users> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        public async Task<IActionResult> Index(string filter = "All")
        {
            var currentUser = await _userManager.GetUserAsync(User);

            var promotionsQuery = _context.Promotions
                .Include(p => p.Event)
                .Where(p => !p.IsDeleted && p.CreatedById == currentUser.Id);

            // Optional filter by expiry
            if (filter == "Active")
                promotionsQuery = promotionsQuery.Where(p => p.ExpiryDate > DateTime.Now);
            else if (filter == "Expired")
                promotionsQuery = promotionsQuery.Where(p => p.ExpiryDate <= DateTime.Now);

            var promotions = await promotionsQuery.ToListAsync();
            ViewBag.CurrentFilter = filter;

            return View(promotions);
        }


        // GET: /Promotions/Create
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);

            // Only get events created by the current user AND not deleted
            var events = _context.Events
                .Where(e => e.OrganizerId == currentUser.Id && !e.IsDeleted)
                .Select(e => new { e.Id, e.Title })
                .ToList();

            ViewBag.Events = new SelectList(events, "Id", "Title");
            return View();
        }



        // POST: /Promotions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Promotion model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Events = _context.Events.ToList(); // repopulate for redisplay
                return View(model);
            }

            // Optional: track who created the promotion
            var currentUser = await _userManager.GetUserAsync(User);
            model.CreatedById = currentUser?.Id;

            _context.Promotions.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        // GET: /Promotions/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var promo = await _context.Promotions.FindAsync(id);
            if (promo == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);

            if (promo.CreatedById != currentUser.Id)
                return Forbid();

            // Only show non-deleted events in dropdown
            var events = _context.Events
                .Where(e => e.OrganizerId == currentUser.Id && !e.IsDeleted)
                .Select(e => new { e.Id, e.Title })
                .ToList();
            ViewBag.Events = new SelectList(events, "Id", "Title", promo.EventId);

            return View(promo);
        }


        // POST: /Promotions/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Promotion model)
        {
            if (id != model.Id) return BadRequest();

            if (!ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                var events = _context.Events
                    .Where(e => e.OrganizerId == currentUser.Id)
                    .Select(e => new { e.Id, e.Title })
                    .ToList();
                ViewBag.Events = new SelectList(events, "Id", "Title", model.EventId);
                return View(model);
            }

            try
            {
                var existing = await _context.Promotions.FindAsync(id);
                if (existing == null) return NotFound();

                var currentUser = await _userManager.GetUserAsync(User);
                if (existing.CreatedById != currentUser.Id) return Forbid();

                // Update fields
                existing.DiscountCode = model.DiscountCode;
                existing.Percentage = model.Percentage;
                existing.ExpiryDate = model.ExpiryDate;
                existing.EventId = model.EventId;

                _context.Update(existing);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            catch
            {
                return View(model);
            }
        }

        // POST: /Promotions/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var promo = await _context.Promotions.FindAsync(id);
            if (promo == null)
                return NotFound();

            // Soft delete
            promo.IsDeleted = true;
            promo.DeletedAt = DateTime.Now;

            _context.Update(promo);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }


    }
}
