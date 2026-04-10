using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEvents.data;
using StarEvents.Models;

public class TicketsController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<Users> _userManager;

    public TicketsController(AppDbContext context, UserManager<Users> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // ---------------------------
    // Public Event Details Page
    // ---------------------------
    [HttpGet]
    public async Task<IActionResult> Details(int eventId)
    {
        var ev = await _context.Events
            .Include(e => e.Seats)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev == null) return NotFound();
        return View(ev); // Anyone can view
    }

    // ---------------------------
    // Buy Seats (Login Required) and onl the customer user can view
    // ---------------------------
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Buy(int eventId)
    {
        var currentUser = await _userManager.GetUserAsync(User);

        if (currentUser != null && await _userManager.IsInRoleAsync(currentUser, "EventOrganizer"))
        {
            TempData["ErrorMessage"] = "Event organizers can't buy tickets. Log in as a customer!";
            return RedirectToAction("Index", "Home");
        }

        var ev = await _context.Events
            .Include(e => e.Seats)
            .FirstOrDefaultAsync(e => e.Id == eventId);

        if (ev == null) return NotFound();

        // 🔹 Count already booked open tickets
        var bookedOpenTickets = await _context.Tickets
            .CountAsync(t => t.EventId == eventId && t.SeatId == null);

        // 🔹 Adjust available open tickets
        ev.GeneralTicketsAvailable = Math.Max(0, ev.GeneralTicketsAvailable - bookedOpenTickets);

        return View(ev);
    }
    // ---------------------------
    // My Tickets (Login Required)
    // ---------------------------
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> MyTickets()
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null)
            return Unauthorized();

        var tickets = await _context.Tickets
            .Include(t => t.Event)
            .Include(t => t.Seat)
            .Where(t => t.UserId == currentUser.Id)
            .OrderByDescending(t => t.Id)
            .ToListAsync();

        return View(tickets);
    }

    // ---------------------------
    // Go to Payment (Login Required)
    // ---------------------------
    // ---------------------------
    // Go to Payment (Login Required)
    // ---------------------------
    [HttpPost]
    [Authorize] // Any logged-in user, we'll check roles manually
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GoToPayment(int eventId, string selectedSeatIds, int generalTicketsCount = 0)
    {
        var currentUser = await _userManager.GetUserAsync(User);

        // Block EventOrganizers from buying
        if (currentUser != null && await _userManager.IsInRoleAsync(currentUser, "EventOrganizer"))
        {
            TempData["ErrorMessage"] = "Event organizers can't buy tickets..Log in a customer!";
            return RedirectToAction("Index", "Home");
        }

        // Parse seat IDs
        List<int> seatIds = new List<int>();
        if (!string.IsNullOrEmpty(selectedSeatIds))
            seatIds = selectedSeatIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        // Make sure **at least one ticket of any type** is selected
        if ((seatIds == null || !seatIds.Any()) && generalTicketsCount <= 0)
        {
            TempData["ErrorMessage"] = "Please select at least one ticket!";
            return RedirectToAction("Buy", new { eventId });
        }

        // Store in TempData for Payment page
        TempData["SelectedSeatIds"] = string.Join(",", seatIds);
        TempData["GeneralTicketCount"] = generalTicketsCount;

        return RedirectToAction("Payment", new { eventId });
    }

    //Payments
    // GET Payment
    [HttpGet]
    [Authorize(Roles = "User")]
    public async Task<IActionResult> Payment(int eventId)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        var ev = await _context.Events.Include(e => e.Seats)
                                       .FirstOrDefaultAsync(e => e.Id == eventId);
        if (ev == null) return NotFound();

        // Pass promotions for this organizer
        var promotions = await _context.Promotions
            .Where(p => p.CreatedById == ev.OrganizerId)
            .Select(p => new { p.DiscountCode, p.Percentage, p.EventId })
            .ToListAsync();
        ViewBag.Promotions = promotions;

        // Existing TempData logic...
        var selectedSeats = new List<Seat>();
        int generalTicketsCount = 0;
        if (TempData["SelectedSeatIds"] != null)
        {
            var seatIds = ((string)TempData["SelectedSeatIds"]).Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
            selectedSeats = ev.Seats.Where(s => seatIds.Contains(s.Id) && !s.IsBooked).ToList();
            TempData.Keep("SelectedSeatIds");
        }
        if (TempData["GeneralTicketCount"] != null)
        {
            generalTicketsCount = Convert.ToInt32(TempData["GeneralTicketCount"]);
            TempData.Keep("GeneralTicketCount");
        }

        ViewBag.SelectedSeats = selectedSeats;
        ViewBag.GeneralTicketCount = generalTicketsCount;
        ViewBag.SavedCards = await _context.SavedCards.Where(c => c.UserId == currentUser.Id).ToListAsync();
        var loyalty = await _context.LoyaltyPoints.FirstOrDefaultAsync(l => l.UserId == currentUser.Id);
        ViewBag.AvailablePoints = loyalty?.Points ?? 0;

        return View(ev);
    }





    [HttpPost]
    [Authorize(Roles = "User")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessPayment(
        int EventId,
        List<int> SelectedSeatIds,
        int generalTicketsCount = 0,
        string CardNumber = null,
        string CardName = null,
        string Expiry = null,
        string CVV = null,
        int? SavedCardId = null,
        string? PromoCode = null,
        int PointsToUse = 0
    )
    {
        // --- Fetch Event ---
        var ev = await _context.Events.Include(e => e.Seats)
                                      .FirstOrDefaultAsync(e => e.Id == EventId);
        if (ev == null)
            return BadRequest("Event not found.");

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        // --- Ensure at least one ticket ---
        if ((SelectedSeatIds == null || !SelectedSeatIds.Any()) && generalTicketsCount <= 0)
        {
            TempData["ErrorMessage"] = "Please select at least one ticket!";
            return RedirectToAction("Payment", new { eventId = EventId });
        }

        // --- Calculate base amount ---
        decimal baseAmount = (SelectedSeatIds?.Count ?? 0) * ev.Price + generalTicketsCount * ev.Price;
        decimal finalAmount = baseAmount;

        // --- Promo code validation ---
        Promotion? promo = null;
        decimal promoDiscount = 0;
        if (!string.IsNullOrEmpty(PromoCode))
        {
            promo = await _context.Promotions
                .Include(p => p.Event)
                .Where(p =>
                    p.DiscountCode == PromoCode &&
                    p.ExpiryDate >= DateTime.Now &&
                    (
                        // Applies to a specific event
                        (p.EventId.HasValue && p.EventId == EventId)
                        ||
                        // Applies to all events of this organizer
                        (!p.EventId.HasValue && p.CreatedById == ev.OrganizerId)
                    )
                )
                .FirstOrDefaultAsync();

            if (promo != null)
            {
                promoDiscount = (finalAmount * (decimal)promo.Percentage) / 100;
                finalAmount -= promoDiscount;
            }
            else
            {
                TempData["ErrorMessage"] = "Invalid or expired promo code.";
                TempData["SelectedSeatIds"] = string.Join(",", SelectedSeatIds ?? new List<int>());
                TempData["GeneralTicketCount"] = generalTicketsCount;
                return RedirectToAction("Payment", new { eventId = EventId });
            }
        }
        // --- Loyalty points ---
        var loyalty = await _context.LoyaltyPoints.FirstOrDefaultAsync(l => l.UserId == currentUser.Id);
        int pointsUsed = 0;
        if (loyalty != null && PointsToUse > 0)
        {
            PointsToUse = Math.Min(PointsToUse, loyalty.Points);
            decimal pointsValue = Math.Min(PointsToUse, finalAmount);
            finalAmount -= pointsValue;
            loyalty.Points -= (int)pointsValue;
            pointsUsed = (int)pointsValue;
        }

        finalAmount = Math.Max(finalAmount, 0);

        // --- Card handling ---
        SavedCard cardToUse;
        if (SavedCardId.HasValue)
        {
            cardToUse = await _context.SavedCards.FindAsync(SavedCardId.Value);
            if (cardToUse == null || cardToUse.UserId != currentUser.Id)
                return BadRequest("Invalid saved card.");
            CardName = cardToUse.CardHolderName;
        }
        else
        {
            if (string.IsNullOrEmpty(CardNumber) || string.IsNullOrEmpty(CardName))
                return BadRequest("Card details are required.");

            string last4 = CardNumber.Length >= 4 ? CardNumber.Substring(CardNumber.Length - 4) : CardNumber;
            cardToUse = new SavedCard
            {
                UserId = currentUser.Id,
                CardHolderName = CardName,
                Last4Digits = last4,
                Expiry = Expiry,
                CardToken = Guid.NewGuid().ToString()
            };
            _context.SavedCards.Add(cardToUse);
            await _context.SaveChangesAsync();
        }

        // --- Payment record ---
        var payment = new Payment
        {
            EventId = EventId,
            UserId = currentUser.Id,
            Amount = finalAmount,
            SavedCardId = cardToUse.Id,
            Status = "Success",
            TransactionId = Guid.NewGuid().ToString(),
            PromotionId = promo?.Id,
            PointsUsed = pointsUsed
        };
        _context.Payments.Add(payment);

        // --- Issue seat-based tickets ---
        if (SelectedSeatIds != null && SelectedSeatIds.Any())
        {
            foreach (var seatId in SelectedSeatIds)
            {
                var seat = ev.Seats.FirstOrDefault(s => s.Id == seatId);
                if (seat == null || seat.IsBooked) continue;

                seat.IsBooked = true;

                _context.Tickets.Add(new Tickets
                {
                    EventId = EventId,
                    UserId = currentUser.Id,
                    Price = ev.Price,
                    Status = "Confirmed",
                    QRCodeData = Guid.NewGuid().ToString(),
                    SeatId = seat.Id
                });
            }
        }

        // --- Issue open tickets ---
        for (int i = 0; i < generalTicketsCount; i++)
        {
            _context.Tickets.Add(new Tickets
            {
                EventId = EventId,
                UserId = currentUser.Id,
                Price = ev.Price,
                Status = "Confirmed",
                QRCodeData = Guid.NewGuid().ToString(),
                SeatId = null // Open ticket
            });
        }

        // --- Earn loyalty points ---
        if (loyalty == null)
        {
            loyalty = new LoyaltyPoint { UserId = currentUser.Id, Points = 0 };
            _context.LoyaltyPoints.Add(loyalty);
        }
        loyalty.Points += (int)(finalAmount / 300);

        await _context.SaveChangesAsync();

        TempData["PaymentCompleted"] = true;
        TempData["SuccessMessage"] =
            $"Payment successful! You paid Rs.{finalAmount:N2}. Earned {(int)(finalAmount / 300)} loyalty points.";

        return RedirectToAction("MyTickets");
    }



}
