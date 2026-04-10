using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEvents.data;
using StarEvents.Models;
using Microsoft.AspNetCore.Mvc.Rendering;


[Authorize(Roles = "EventOrganizer")]

public class EventsController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<Users> _userManager;

    public EventsController(AppDbContext context, UserManager<Users> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Events/MyEvents
    public async Task<IActionResult> Index(string filter = "All")
    {
        var currentUser = await _userManager.GetUserAsync(User);
        var events = await _context.Events
            .Include(e => e.Tickets)
            .Where(e => e.OrganizerId == currentUser.Id && !e.IsDeleted)
            .ToListAsync();

        ViewBag.CurrentFilter = filter;

        var today = DateTime.Today;

        events = filter switch
        {
            "Upcoming" => events
                .Where(e => e.Date >= today && GetTicketsAvailable(e) > 0)
                .ToList(),

            "Ended" => events
                .Where(e => e.Date < today)
                .ToList(),

            "SoldOut" => events
                .Where(e => GetTicketsAvailable(e) == 0 && e.Date >= today)
                .ToList(),

            _ => events // "All"
        };

        return View(events);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var ev = await _context.Events
            .Include(e => e.Tickets)
            .Include(e => e.Seats)
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);

        if (ev == null) return NotFound();

        if (User.Identity?.IsAuthenticated == true)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (await _userManager.IsInRoleAsync(currentUser, "EventOrganizer"))
                ViewData["BuyMessage"] = "Event Organizers cannot buy tickets for events. Log in as a customer!";
        }
        else
        {
            ViewData["BuyMessage"] = "Please log in as a User to buy tickets.";
        }

        return View(ev);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();              // fills ViewBag.CategoryList (+ "Other")
        return View(new EventModel());            // optional: pass a new model
    }



    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventModel model, IFormFile? ImageFile)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        model.OrganizerId = currentUser.Id;

        if (!ModelState.IsValid) return View(model);

        // Handle image upload
        if (ImageFile != null && ImageFile.Length > 0)
        {
            var fileName = Guid.NewGuid() + Path.GetExtension(ImageFile.FileName);
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/Events", fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            using var stream = new FileStream(filePath, FileMode.Create);
            await ImageFile.CopyToAsync(stream);

            model.Image = "/images/Events/" + fileName;
        }

        _context.Events.Add(model);
        await _context.SaveChangesAsync();

        // Generate seats if needed
        if ((model.TicketType == "Seat" || model.TicketType == "Both") &&
            (model.Rows ?? 0) > 0 && (model.SeatsPerRow ?? 0) > 0)
        {
            await GenerateSeatsAsync(model.Id, model.Rows.Value, model.SeatsPerRow.Value);
        }

        TempData["SuccessMessage"] = "Event created successfully!";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategoriesAsync(string? selected = null)
    {
        var categories = await _context.Events
            .Where(e => !string.IsNullOrWhiteSpace(e.Category))
            .Select(e => e.Category!.Trim())
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        // If you want to allow a new/custom category, keep an "Other" option:
        categories.Add("Other");

        ViewBag.CategoryList = new SelectList(categories, selected);
    }

    // GET: Events/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        var ev = await _context.Events
     .Include(e => e.Seats)
     .Include(e => e.Tickets)
     .FirstOrDefaultAsync(e => e.Id == id && e.OrganizerId == currentUser.Id && !e.IsDeleted);


        if (ev == null) return NotFound();
        await LoadCategoriesAsync(ev.Category);   // pre-select current category
        return View(ev);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EventModel model, IFormFile? ImageFile)
    {
        if (id != model.Id) return BadRequest();

        var currentUser = await _userManager.GetUserAsync(User);
        var ev = await _context.Events
            .Include(e => e.Seats)
            .Include(e => e.Tickets)
            .FirstOrDefaultAsync(e => e.Id == id && e.OrganizerId == currentUser.Id && !e.IsDeleted);

        if (ev == null) return NotFound();

        // Handle "Other" category
        if (string.Equals(model.Category, "Other", StringComparison.OrdinalIgnoreCase))
        {
            var custom = (Request.Form["CustomCategory"].ToString() ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(custom))
                model.Category = custom;
        }

        // Future date validation
        if (model.Date < DateTime.Today)
            ModelState.AddModelError("Date", "Event date must be in the future.");

        // Conditional validation for ticket type
        if (model.TicketType is "Seat" or "Both")
        {
            if (!model.Rows.HasValue || !model.SeatsPerRow.HasValue)
                ModelState.AddModelError("", "Rows and Seats per Row are required for seat-based tickets.");
        }

        if (model.TicketType is "Open" or "Both")
        {
            if (model.GeneralTicketsAvailable <= 0)
                ModelState.AddModelError("", "General Tickets Available is required for open tickets.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(model.Category);
            return View(model);
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Update scalar fields
            ev.Title = model.Title;
            ev.Category = model.Category;
            ev.Description = model.Description;
            ev.Date = model.Date;
            ev.Location = model.Location;
            ev.Price = model.Price;

            // Handle image upload
            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = Guid.NewGuid() + Path.GetExtension(ImageFile.FileName);
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/Events", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                using var stream = new FileStream(filePath, FileMode.Create);
                await ImageFile.CopyToAsync(stream);
                ev.Image = "/images/Events/" + fileName;
            }

            bool ticketsSold = ev.Tickets != null && ev.Tickets.Any();
            bool ticketTypeChanged = ev.TicketType != model.TicketType;
            bool seatConfigChanged = (ev.Rows.GetValueOrDefault() != model.Rows.GetValueOrDefault()) ||
                                     (ev.SeatsPerRow.GetValueOrDefault() != model.SeatsPerRow.GetValueOrDefault());

            if (!ticketsSold)
            {
                // Update ticket type and general tickets
                ev.TicketType = model.TicketType;
                ev.GeneralTicketsAvailable = (model.TicketType is "Open" or "Both") ? model.GeneralTicketsAvailable : 0;

                if (model.TicketType is "Seat" or "Both")
                {
                    if (ticketTypeChanged || seatConfigChanged)
                    {
                        // Preserve booked seats
                        var bookedSeats = ev.Seats.Where(s => s.IsBooked).ToList();

                        // Remove all unbooked seats
                        var toRemove = ev.Seats.Where(s => !s.IsBooked).ToList();
                        _context.Seats.RemoveRange(toRemove);

                        // Generate new seats
                        if ((model.Rows ?? 0) > 0 && (model.SeatsPerRow ?? 0) > 0)
                            await GenerateSeatsAsync(ev.Id, model.Rows.Value, model.SeatsPerRow.Value, bookedSeats);
                    }

                    ev.Rows = model.Rows;
                    ev.SeatsPerRow = model.SeatsPerRow;
                }
                else // Open only
                {
                    // Remove all unbooked seats
                    var unbookedSeats = ev.Seats.Where(s => !s.IsBooked).ToList();
                    _context.Seats.RemoveRange(unbookedSeats);

                    ev.Rows = null;
                    ev.SeatsPerRow = null;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = "Event updated successfully!";
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "Failed to update event. Try again.");
            await LoadCategoriesAsync(model.Category);
            return View(model);
        }
    }

    // POST: Events-Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ev = await _context.Events
            .Include(e => e.Tickets)
            .Include(e => e.Seats)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev == null) return NotFound();

        // ✅ Prevent deletion if any ticket is booked
        if (ev.Tickets != null && ev.Tickets.Any())
        {
            TempData["ErrorMessage"] = "Cannot delete this event because customers have already booked tickets for it.";
            return RedirectToAction(nameof(Index));
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Soft delete event
            ev.IsDeleted = true;
            ev.DeletedAt = DateTime.Now;
            _context.Events.Update(ev);

            // Soft delete promotions linked to this event only (not global)
            var linkedPromotions = await _context.Promotions
                .Where(p => p.EventId == ev.Id && !p.IsDeleted)
                .ToListAsync();

            foreach (var promo in linkedPromotions)
            {
                promo.IsDeleted = true;
                promo.DeletedAt = DateTime.Now;
                _context.Promotions.Update(promo);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = "Event and its associated promotions deleted successfully!";
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "Failed to delete the event. Try again.";
            return RedirectToAction(nameof(Index));
        }
    }



    #region Helper Methods

    private async Task GenerateSeatsAsync(int eventId, int rows, int seatsPerRow, List<Seat>? bookedSeats = null)
    {
        bookedSeats ??= new List<Seat>();

        // Fetch existing seats from DB
        var existingSeats = await _context.Seats
            .Where(s => s.EventId == eventId)
            .ToListAsync();

        for (int r = 0; r < rows; r++)
        {
            char rowLetter = (char)('A' + r);
            for (int s = 1; s <= seatsPerRow; s++)
            {
                // Skip booked or already existing seats
                if (bookedSeats.Any(bs => bs.Row == rowLetter.ToString() && bs.Number == s)) continue;
                if (existingSeats.Any(es => es.Row == rowLetter.ToString() && es.Number == s)) continue;

                _context.Seats.Add(new Seat
                {
                    EventId = eventId,
                    Row = rowLetter.ToString(),
                    Number = s,
                    IsBooked = false
                });
            }
        }

        await _context.SaveChangesAsync();
    }


    private int GetTicketsAvailable(EventModel e)
    {
        int totalSeatTickets = (e.Rows ?? 0) * (e.SeatsPerRow ?? 0);
        int totalTickets = totalSeatTickets + e.GeneralTicketsAvailable;
        int ticketsSold = e.Tickets?.Count ?? 0;
        return totalTickets - ticketsSold;
    }

    #endregion
}
