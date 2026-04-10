using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StarEvents.data;
using StarEvents.Models;
using StarEvents.ViewModels;
using System;
using System.Linq;
using System.Net.Sockets;

namespace StarEvents.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Users> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IWebHostEnvironment _environment;

        public AdminController(AppDbContext context, UserManager<Users> userManager, RoleManager<IdentityRole> roleManager, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            // Dashboard summary
            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.TotalEvents = await _context.Events.CountAsync();
            ViewBag.TotalTickets = await _context.Tickets.CountAsync();
            ViewBag.TotalRevenue = await _context.Payments.SumAsync(p => p.Amount);

            // Latest Users (top 5 by CreatedAt)
            var latestUsers = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .ToListAsync();

            var usersWithRoles = new List<dynamic>();
            foreach (var user in latestUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);
                usersWithRoles.Add(new
                {
                    user.Id,
                    user.FullName,
                    user.Email,
                    Role = roles.FirstOrDefault() ?? "User",
                    user.CreatedAt
                });
            }
            ViewBag.LatestUsers = usersWithRoles;

            // Latest Events (top 5 by CreatedAt)
            var latestEvents = await _context.Events
                .OrderByDescending(e => e.CreatedAt)
                .Take(5)
                .Include(e => e.Tickets)
                .ToListAsync();

            ViewBag.LatestEvents = latestEvents.Select(e => new
            {
                e.Title,
                e.Date,
                TicketsSold = e.Tickets?.Count ?? 0
            }).ToList();

            // Chart Data (monthly revenue)
            ViewBag.RevenueMonths = Enumerable.Range(1, 12)
                .Select(m => new DateTime(DateTime.Now.Year, m, 1).ToString("MMM"))
                .ToList();

            var revenuePerMonth = await _context.Payments
                .GroupBy(p => p.CreatedAt.Month)
                .Select(g => g.Sum(p => p.Amount))
                .ToListAsync();

            // Ensure 12 months (fill missing months with 0)
            var revenueData = new decimal[12];
            for (int i = 0; i < revenuePerMonth.Count; i++)
            {
                revenueData[i] = revenuePerMonth.ElementAtOrDefault(i);
            }
            ViewBag.RevenueData = revenueData;

            // Tickets Sold per Event (Top 5)
            var topEvents = await _context.Events
                .Include(e => e.Tickets)
                .Take(5)
                .ToListAsync();

            ViewBag.TicketEventNames = topEvents.Select(e => e.Title).ToList();
            ViewBag.TicketsSoldData = topEvents.Select(e => e.Tickets?.Count ?? 0).ToList();

            return View();
        }



        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageUsers(bool showDeleted = false)
        {
            var usersQuery = _context.Users.AsQueryable();

            // Only show active users unless showDeleted is true
            if (!showDeleted)
            {
                usersQuery = usersQuery.Where(u => u.IsActive);
            }

            var users = await usersQuery.ToListAsync();
            var userList = new List<dynamic>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userList.Add(new
                {
                    user.Id,
                    user.FullName,
                    user.Email,
                    Role = roles.FirstOrDefault() ?? "User",
                    user.CreatedAt,
                    user.IsActive
                });
            }

            ViewBag.Users = userList;
            ViewBag.ShowDeleted = showDeleted; // send toggle state to view
            return View();
        }

        // ---------------- CREATE USER ----------------

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult CreateUser()
        {
            ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
            return View();
        }


        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(CreateUserViewModel model)
        {
            ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();

            if (!ModelState.IsValid)
                return View(model);

            // Check if email already exists
            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "Email is already registered.");
                return View(model);
            }

            var newUser = new Users
            {
                FullName = model.FullName,
                Email = model.Email,
                UserName = model.Email,
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(newUser, model.Password);

            if (result.Succeeded)
            {
                // Assign role if selected
                if (!string.IsNullOrEmpty(model.Role))
                    await _userManager.AddToRoleAsync(newUser, model.Role);

                // Optional: Create blank profile
                var profile = new UserProfile
                {
                    Id = newUser.Id,
                    Gender = model.Gender,
                    Address = model.Address,
                    IdentityCard = model.IdentityCard,
                    DateOfBirth = model.DateOfBirth
                };

                _context.UserProfile.Add(profile);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "User created successfully!";
                return RedirectToAction("ManageUsers");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageTickets()
        {
            var tickets = await _context.Tickets
                .Include(t => t.User)       // Include the User
                .Include(t => t.Event)      // Include the Event
                .Include(t => t.Seat)       // Include the Seat
                .ToListAsync();

            return View(tickets);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleUserStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                user.IsActive = !user.IsActive;  // <-- toggle the actual active status
                await _userManager.UpdateAsync(user);
            }
            return RedirectToAction("ManageUsers");
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            // Fetch UserProfile
            var profile = await _context.UserProfile.FirstOrDefaultAsync(up => up.Id == user.Id);

            var model = new EditUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = roles.FirstOrDefault(),
                Gender = profile?.Gender,
                Address = profile?.Address,
                IdentityCard = profile?.IdentityCard,
                DateOfBirth = profile?.DateOfBirth
            };

            ViewBag.AllRoles = _roleManager.Roles.Select(r => r.Name).ToList();
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditUser(EditUserViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
                return NotFound();

            // Prevent admin changing their own role
            if (user.Id != _userManager.GetUserId(User) && !string.IsNullOrEmpty(model.Role))
            {
                var currentRoles = await _userManager.GetRolesAsync(user);
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, model.Role);
            }

            // Update Identity fields only if provided
            if (!string.IsNullOrEmpty(model.FullName))
                user.FullName = model.FullName;

            if (!string.IsNullOrEmpty(model.Email) && model.Email != user.Email)
            {
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    ModelState.AddModelError("Email", "This email is already taken by another account.");
                    return View(model);
                }

                var setEmailResult = await _userManager.SetEmailAsync(user, model.Email);
                var setUserNameResult = await _userManager.SetUserNameAsync(user, model.Email);

                if (!setEmailResult.Succeeded || !setUserNameResult.Succeeded)
                {
                    foreach (var error in setEmailResult.Errors.Concat(setUserNameResult.Errors))
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }
            }

            await _userManager.UpdateAsync(user);

            // Handle UserProfile
            var profile = await _context.UserProfile.FirstOrDefaultAsync(up => up.Id == user.Id);
            if (profile == null)
            {
                profile = new UserProfile { Id = user.Id };
                _context.UserProfile.Add(profile);
            }

            if (!string.IsNullOrEmpty(model.Gender)) profile.Gender = model.Gender;
            if (!string.IsNullOrEmpty(model.Address)) profile.Address = model.Address;
            if (!string.IsNullOrEmpty(model.IdentityCard)) profile.IdentityCard = model.IdentityCard;
            if (model.DateOfBirth.HasValue) profile.DateOfBirth = model.DateOfBirth;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "User updated successfully!";
            return RedirectToAction("ManageUsers");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManageEvents(bool showDeleted = false)
        {
            var eventsQuery = _context.Events
                .Include(e => e.Organizer)
                .OrderByDescending(e => e.CreatedAt)
                .AsQueryable();

            // Apply filter based on showDeleted toggle
            if (!showDeleted)
                eventsQuery = eventsQuery.Where(e => !e.IsDeleted);

            var events = await eventsQuery.ToListAsync();

            var eventVMs = events.Select(e => new EventViewModel
            {
                Id = e.Id,
                Title = e.Title,
                Category = e.Category,
                Description = e.Description,
                Date = e.Date,
                Location = e.Location,
                Price = e.Price,
                TicketType = e.TicketType,
                Rows = e.Rows ?? 0,
                SeatsPerRow = e.SeatsPerRow ?? 0,
                GeneralTicketsAvailable = e.GeneralTicketsAvailable,
                OrganizerName = e.Organizer?.FullName ?? "N/A",
                IsDeleted = e.IsDeleted,
                DeletedAt = e.DeletedAt
            }).ToList();

            ViewBag.ShowDeleted = showDeleted; // for button text
            return View(eventVMs);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateEvent()
        {
            // Category list
            var categories = await _context.Events
                .Where(e => !string.IsNullOrEmpty(e.Category))
                .Select(e => e.Category!.Trim())
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            categories.Add("Other");

            ViewBag.CategoryList = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(categories);

            // Organizer list (users in EventOrganizer role)
            var organizerRole = await _roleManager.FindByNameAsync("EventOrganizer");
            var organizers = new List<Users>();

            if (organizerRole != null)
            {
                var userIdsInRole = await _context.UserRoles
                    .Where(ur => ur.RoleId == organizerRole.Id)
                    .Select(ur => ur.UserId)
                    .ToListAsync();

                organizers = await _context.Users
                    .Where(u => userIdsInRole.Contains(u.Id) && u.IsActive)
                    .OrderBy(u => u.FullName)
                    .ToListAsync();
            }

            ViewBag.OrganizerList = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
                organizers, "Id", "FullName"
            );

            await LoadCreateEventDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateEvent(EventViewModel model, IFormFile? ImageFile)
        {
            // --- 1️⃣ Basic validation ---
            if (!ModelState.IsValid)
            {
                await LoadCreateEventDropdowns();
                TempData["ErrorMessage"] = "Please correct the form errors.";
                return View(model);
            }

            if (string.IsNullOrEmpty(model.OrganizerId))
            {
                await LoadCreateEventDropdowns();
                TempData["ErrorMessage"] = "Please select an event organizer.";
                return View(model);
            }

            // --- 2️⃣ Ticket type validation (minimum total 3 tickets) ---
            int totalSeats = (model.Rows ?? 0) * (model.SeatsPerRow ?? 0);
            int generalTickets = model.GeneralTicketsAvailable;

            if (model.TicketType == "Seat" && totalSeats < 3)
            {
                await LoadCreateEventDropdowns();
                TempData["ErrorMessage"] = "Total seats (Rows x SeatsPerRow) must be at least 3 for Seat type.";
                return View(model);
            }

            if (model.TicketType == "Open" && generalTickets < 3)
            {
                await LoadCreateEventDropdowns();
                TempData["ErrorMessage"] = "At least 3 general tickets must be available for Open type.";
                return View(model);
            }

            if (model.TicketType == "Both" && (totalSeats + generalTickets) < 3)
            {
                await LoadCreateEventDropdowns();
                TempData["ErrorMessage"] = "Total tickets (seated + general) must be at least 3 for Both type.";
                return View(model);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // --- 3️⃣ Handle image upload ---
                string imagePath = "/uploads/events/default.png";
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var uploadDir = Path.Combine(_environment.WebRootPath, "uploads/events");
                    if (!Directory.Exists(uploadDir))
                        Directory.CreateDirectory(uploadDir);

                    var uniqueFileName = Guid.NewGuid() + "_" + Path.GetFileName(ImageFile.FileName);
                    var filePath = Path.Combine(uploadDir, uniqueFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await ImageFile.CopyToAsync(stream);

                    imagePath = "/uploads/events/" + uniqueFileName;
                }

                // --- 4️⃣ Build event object ---
                var newEvent = new EventModel
                {
                    Title = model.Title,
                    Category = (model.Category == "Other" && !string.IsNullOrEmpty(Request.Form["customCategoryInput"]))
                        ? Request.Form["customCategoryInput"]
                        : model.Category,
                    Description = model.Description,
                    Date = model.Date,
                    Location = model.Location,
                    Price = model.Price,
                    TicketType = model.TicketType,
                    Rows = model.Rows,
                    SeatsPerRow = model.SeatsPerRow,
                    GeneralTicketsAvailable = model.GeneralTicketsAvailable,
                    CreatedAt = DateTime.Now,
                    OrganizerId = model.OrganizerId,
                    Image = imagePath,
                    IsDeleted = false
                };

                _context.Events.Add(newEvent);
                await _context.SaveChangesAsync();

                // --- 5️⃣ Generate seats if required ---
                if (model.TicketType == "Seat" || model.TicketType == "Both")
                {
                    await GenerateSeatsAsync(newEvent.Id, model.Rows ?? 0, model.SeatsPerRow ?? 0);
                }

                await transaction.CommitAsync();
                TempData["SuccessMessage"] = "Event created successfully!";
                return RedirectToAction("ManageEvents");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = $"Failed to create event. Error: {ex.Message}";
                await LoadCreateEventDropdowns();
                return View(model);
            }
        }



        private async Task LoadCreateEventDropdowns(string? selectedCategory = null)
        {
            var categories = await _context.Events
                .Where(e => !string.IsNullOrWhiteSpace(e.Category))
                .Select(e => e.Category!.Trim())
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            if (!categories.Contains("Other"))
                categories.Add("Other");

            ViewBag.CategoryList = new SelectList(categories, selectedCategory);

            // Organizer list
            var organizerRole = await _roleManager.FindByNameAsync("EventOrganizer");
            var organizers = new List<Users>();
            if (organizerRole != null)
            {
                var userIdsInRole = await _context.UserRoles
                    .Where(ur => ur.RoleId == organizerRole.Id)
                    .Select(ur => ur.UserId)
                    .ToListAsync();

                organizers = await _context.Users
                    .Where(u => userIdsInRole.Contains(u.Id) && u.IsActive)
                    .OrderBy(u => u.FullName)
                    .ToListAsync();
            }

            ViewBag.OrganizerList = new SelectList(organizers, "Id", "FullName");
        }


        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditEvent(int id)
        {
            var ev = await _context.Events
                .Include(e => e.Seats)
                .Include(e => e.Tickets)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (ev == null)
                return NotFound();

            var model = new EventViewModel
            {
                Id = ev.Id,
                Title = ev.Title,
                Category = ev.Category,
                Description = ev.Description,
                Date = ev.Date,
                Location = ev.Location,
                Price = ev.Price,
                TicketType = ev.TicketType,
                Rows = ev.Rows ?? 0,
                SeatsPerRow = ev.SeatsPerRow ?? 0,
                GeneralTicketsAvailable = ev.GeneralTicketsAvailable,
                ExistingImagePath = ev.Image // <-- important to display current image
            };

            // Populate categories for dropdown
            var categories = await _context.Events
                .Where(e => !string.IsNullOrEmpty(e.Category))
                .Select(e => e.Category!.Trim())
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            if (!categories.Contains(ev.Category))
                categories.Add(ev.Category);

            categories.Add("Other"); // always include "Other"
            ViewBag.CategoryList = new SelectList(categories, ev.Category);

            // Organizer list
            var organizerRole = await _roleManager.FindByNameAsync("EventOrganizer");
            var organizers = new List<Users>();
            if (organizerRole != null)
            {
                var userIdsInRole = await _context.UserRoles
                    .Where(ur => ur.RoleId == organizerRole.Id)
                    .Select(ur => ur.UserId)
                    .ToListAsync();

                organizers = await _context.Users
                    .Where(u => userIdsInRole.Contains(u.Id) && u.IsActive)
                    .OrderBy(u => u.FullName)
                    .ToListAsync();
            }

            ViewBag.OrganizerList = new SelectList(organizers, "Id", "FullName", ev.OrganizerId);

            return View(model);
        }

     [HttpPost]
[ValidateAntiForgeryToken]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> EditEvent(EventViewModel model, IFormFile? ImageFile)
{
    if (!ModelState.IsValid)
    {
        TempData["ErrorMessage"] = "Please correct the form errors.";
        await LoadCreateEventDropdowns(model.Category);
        return View(model);
    }

    var ev = await _context.Events
        .Include(e => e.Seats)
        .Include(e => e.Tickets)
        .FirstOrDefaultAsync(e => e.Id == model.Id);

    if (ev == null)
    {
        TempData["ErrorMessage"] = "Event not found.";
        return RedirectToAction("ManageEvents");
    }

    // --- Check if anything changed ---
    bool hasChanges = ev.Title != model.Title ||
                      ev.Description != model.Description ||
                      ev.Date != model.Date ||
                      ev.Location != model.Location ||
                      ev.Price != model.Price ||
                      ev.OrganizerId != model.OrganizerId ||
                      ev.Category != (model.Category == "Other" && !string.IsNullOrEmpty(Request.Form["customCategoryInput"])
                                      ? Request.Form["customCategoryInput"]
                                      : model.Category) ||
                      ev.TicketType != model.TicketType ||
                      ev.Rows != model.Rows ||
                      ev.SeatsPerRow != model.SeatsPerRow ||
                      ev.GeneralTicketsAvailable != model.GeneralTicketsAvailable ||
                      (ImageFile != null && ImageFile.Length > 0);

    if (!hasChanges)
    {
        TempData["InfoMessage"] = "No changes were made to this event.";
        return RedirectToAction("ManageEvents");
    }

    using var transaction = await _context.Database.BeginTransactionAsync();
    try
    {
        // --- Update basic info ---
        ev.Title = model.Title;
        ev.Description = model.Description;
        ev.Date = model.Date;
        ev.Location = model.Location;
        ev.Price = model.Price;
        ev.OrganizerId = model.OrganizerId;

        // --- Handle category ---
        ev.Category = model.Category == "Other" && !string.IsNullOrEmpty(Request.Form["customCategoryInput"])
            ? Request.Form["customCategoryInput"]
            : model.Category;

        // --- Handle image upload ---
        if (ImageFile != null && ImageFile.Length > 0)
        {
            var uploadDir = Path.Combine(_environment.WebRootPath, "uploads/events");
            if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

            var uniqueFileName = Guid.NewGuid() + "_" + Path.GetFileName(ImageFile.FileName);
            var filePath = Path.Combine(uploadDir, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
                await ImageFile.CopyToAsync(stream);

            ev.Image = "/uploads/events/" + uniqueFileName;
        }

        // --- Ticket logic remains unchanged ---
        var seats = ev.Seats ?? new List<Seat>();
        var tickets = ev.Tickets ?? new List<Tickets>();

        int bookedSeatsCount = seats.Count(s => s.IsBooked);
        int bookedGeneralTickets = tickets.Count(t => t.SeatId == null);

        bool ticketsExist = bookedSeatsCount > 0 || bookedGeneralTickets > 0;

        int newSeatCapacity = (model.Rows ?? 0) * (model.SeatsPerRow ?? 0);
        int newGeneralTickets = model.GeneralTicketsAvailable;
        int totalTickets = newSeatCapacity + newGeneralTickets;

        if ((model.TicketType == "Seat" && newSeatCapacity < 3) ||
            (model.TicketType == "Open" && newGeneralTickets < 3) ||
            (model.TicketType == "Both" && totalTickets < 3))
        {
            TempData["ErrorMessage"] = "Total tickets must be at least 3 for the selected ticket type.";
            await LoadCreateEventDropdowns(model.Category);
            return View(model);
        }

        if (ticketsExist)
        {
            if (ev.TicketType != model.TicketType)
            {
                TempData["ErrorMessage"] = "Cannot change ticket type because tickets have already been sold.";
                await LoadCreateEventDropdowns(model.Category);
                return View(model);
            }

            if (newSeatCapacity < bookedSeatsCount)
            {
                TempData["ErrorMessage"] = "Cannot reduce seat layout below booked seats.";
                await LoadCreateEventDropdowns(model.Category);
                return View(model);
            }

            if (newGeneralTickets < bookedGeneralTickets)
            {
                TempData["ErrorMessage"] = "Cannot reduce general tickets below already booked.";
                await LoadCreateEventDropdowns(model.Category);
                return View(model);
            }
        }

        ev.TicketType = model.TicketType;
        ev.Rows = model.Rows;
        ev.SeatsPerRow = model.SeatsPerRow;
        ev.GeneralTicketsAvailable = model.GeneralTicketsAvailable;

        if (ev.TicketType == "Seat" || ev.TicketType == "Both")
        {
            var unbookedSeats = seats.Where(s => !s.IsBooked).ToList();
            if (unbookedSeats.Any()) _context.Seats.RemoveRange(unbookedSeats);

            await GenerateSeatsAsync(ev.Id, model.Rows ?? 0, model.SeatsPerRow ?? 0);
        }
        else if (ev.TicketType == "Open")
        {
            if (seats.Any()) _context.Seats.RemoveRange(seats);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["SuccessMessage"] = "Event updated successfully!";
        return RedirectToAction("ManageEvents");
    }
    catch
    {
        await transaction.RollbackAsync();
        TempData["ErrorMessage"] = "Failed to update event. Try again.";
        await LoadCreateEventDropdowns(model.Category);
        return View(model);
    }
}




        private async Task GenerateSeatsAsync(int eventId, int rows, int seatsPerRow)
        {
            // Skip if values are zero
            if (rows <= 0 || seatsPerRow <= 0)
                return;

            for (int r = 0; r < rows; r++)
            {
                char rowLetter = (char)('A' + r);
                for (int s = 1; s <= seatsPerRow; s++)
                {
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



        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("ManageUsers");
            }

            // ----------------- CHECK FOR BOOKED TICKETS -----------------
            bool hasUserTickets = await _context.Tickets.AnyAsync(t => t.UserId == id && t.SeatId != null);
            if (hasUserTickets)
            {
                TempData["ErrorMessage"] = "Cannot delete user because they have booked tickets.";
                return RedirectToAction("ManageUsers");
            }

            // ----------------- CHECK FOR ORGANIZER EVENTS -----------------
            var roles = await _userManager.GetRolesAsync(user);
            bool isOrganizer = roles.Contains("EventOrganizer");

            if (isOrganizer)
            {
                var organizerEvents = await _context.Events
                    .Include(e => e.Tickets)
                    .Include(e => e.Seats)
                    .Where(e => e.OrganizerId == id)
                    .ToListAsync();

                bool hasBookedTickets = organizerEvents.Any(e => e.Tickets.Any(t => t.SeatId != null || t.UserId != null));
                if (hasBookedTickets)
                {
                    TempData["ErrorMessage"] = "Cannot delete organizer because one or more of their events have booked tickets.";
                    return RedirectToAction("ManageUsers");
                }
            }

            // ----------------- DELETE USER -----------------
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Soft-delete organizer events (if any)
                if (isOrganizer)
                {
                    var organizerEvents = await _context.Events
                        .Include(e => e.Seats)
                        .Where(e => e.OrganizerId == id)
                        .ToListAsync();

                    foreach (var ev in organizerEvents)
                    {
                        var unbookedSeats = ev.Seats.Where(s => !s.IsBooked).ToList();
                        if (unbookedSeats.Any())
                            _context.Seats.RemoveRange(unbookedSeats);

                        ev.IsDeleted = true;
                        ev.DeletedAt = DateTime.Now;
                        _context.Events.Update(ev);
                    }
                }

                // Delete user profile
                var profile = await _context.UserProfile.FirstOrDefaultAsync(up => up.Id == user.Id);
                if (profile != null)
                    _context.UserProfile.Remove(profile);

                // Delete user
                await _userManager.DeleteAsync(user);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "User deleted successfully!";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = $"Failed to delete user: {ex.Message}";
            }

            return RedirectToAction("ManageUsers");
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            var ev = await _context.Events
                .Include(e => e.Seats)
                .Include(e => e.Tickets)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (ev == null)
            {
                TempData["ErrorMessage"] = "Event not found.";
                return RedirectToAction("ManageEvents");
            }

            // Check for booked tickets
            bool hasBookedTickets = ev.Tickets.Any(t => t.SeatId != null || t.UserId != null);
            if (hasBookedTickets)
            {
                TempData["ErrorMessage"] = "Cannot delete this event because tickets have already been booked.";
                return RedirectToAction("ManageEvents");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Remove unbooked seats
                var unbookedSeats = ev.Seats.Where(s => !s.IsBooked).ToList();
                if (unbookedSeats.Any())
                    _context.Seats.RemoveRange(unbookedSeats);

                // Mark event as deleted
                ev.IsDeleted = true;
                ev.DeletedAt = DateTime.Now;
                _context.Events.Update(ev);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Event deleted successfully!";
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Failed to delete event. Try again.";
            }

            return RedirectToAction("ManageEvents");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RestoreEvent(int id)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == id);

            if (ev == null)
            {
                TempData["ErrorMessage"] = "Event not found.";
                return RedirectToAction("ManageEvents");
            }

            if (!ev.IsDeleted)
            {
                TempData["ErrorMessage"] = "Event is not deleted.";
                return RedirectToAction("ManageEvents");
            }

            ev.IsDeleted = false;
            ev.DeletedAt = null;

            _context.Events.Update(ev);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Event restored successfully!";
            return RedirectToAction("ManageEvents");
        }


    }
}

