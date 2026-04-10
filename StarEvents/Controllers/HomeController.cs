using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StarEvents.data;
using StarEvents.Models;
using StarEvents.ViewModels;
using System.Diagnostics;

namespace StarEvents.Controllers
{

    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;
        private readonly UserManager<Users> _userManager;

        public HomeController(ILogger<HomeController> logger, AppDbContext context, UserManager<Users> userManager)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }


        public async Task<IActionResult> Index()
        {
            // If the user is authenticated and is an Admin, redirect to Admin dashboard
            if (User.Identity.IsAuthenticated && User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            // For all other users (authenticated or not), show the events
            var events = await _context.Events
                .Include(e => e.Tickets)
                .ToListAsync();

            return View(events);
        }

        public IActionResult About()
        {
            return View();
        }


        [Authorize(Roles = "Admin")]
        public IActionResult Admin()
        {
            return View();
        }

        [Authorize(Roles = "User")]
        public IActionResult UserAccess()
        {
            return View();
        }

        [Authorize(Roles = "EventOrganizer")]
        public IActionResult EventOrganizer()
        {
            return View();
        }


        [Authorize]
        public IActionResult Profile()
        {
            // Check the user's role dynamically
            if (User.IsInRole("Admin"))
            {
                return View("Profile"); // Admin's profile view
            }
            else if (User.IsInRole("User"))
            {
                return View("Profile"); // User's profile view
            }
            else if (User.IsInRole("EventOrganizer"))
            {
                return View("Profile"); // Event Organizer's profile view
            }
            else
            {
                // Redirect to a default page or return an error if no role matches
                return RedirectToAction("Index", "Home");
            }
        }


        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }









    }
}
