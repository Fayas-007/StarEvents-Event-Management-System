using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using StarEvents.data;
using StarEvents.Models;
using StarEvents.ViewModels;

namespace StarEvents.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<Users> signInManager;
        private readonly UserManager<Users> userManager;
        private readonly RoleManager<IdentityRole> roleManager;
        private readonly AppDbContext _context;  // Inject AppDbContext
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AccountController(SignInManager<Users> signInManager, UserManager<Users> userManager, RoleManager<IdentityRole> roleManager, AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            this.signInManager = signInManager;
            this.userManager = userManager;
            this.roleManager = roleManager;
            _context = context;  // Initialize the DbContext
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet]
        public IActionResult Login(bool deactivated = false)
        {
            if (deactivated)
            {
                ViewBag.DeactivatedMessage = "Your account has been deactivated. Please contact support.";
            }

            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // ✅ Check if user is deactivated
            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Your account is deactivated. Please contact support.");
                return View(model);
            }

            var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                // Check roles and redirect accordingly
                if (await userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "Admin"); // Admin Dashboard
                }
                else
                {
                    return RedirectToAction("Index", "Home"); // Normal Home page
                }
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }


        //[HttpGet]
        //public IActionResult Register()
        //{
        //    return View();
        //}


        [HttpGet]
        public IActionResult Register(string role)
        {
            // Check if the role parameter is passed correctly
            if (string.IsNullOrEmpty(role))
            {
                role = "User"; // Default to User role if no role is specified
            }

            // Log or inspect the role
            Console.WriteLine($"Received role: {role}");  // This is just for debugging; you can use a logger instead

            var model = new RegisterViewModel
            {
                Role = role
            };

            return View(model); // Pass the role to the view
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // Log or inspect the role when the form is submitted
            Console.WriteLine($"Role being submitted: {model.Role}");  // This is just for debugging; you can use a logger instead

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new Users
            {
                FullName = model.Name,
                UserName = model.Email,
                NormalizedUserName = model.Email.ToUpper(),
                Email = model.Email,
                NormalizedEmail = model.Email.ToUpper()
            };

            var result = await userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var role = model.Role; // Role received from the form

                // Ensure the role exists
                var roleExist = await roleManager.RoleExistsAsync(role);
                if (!roleExist)
                {
                    var newRole = new IdentityRole(role);
                    await roleManager.CreateAsync(newRole);
                }

                await userManager.AddToRoleAsync(user, role); // Assign the role to the user

                // Don't sign in yet. Redirect to login with account created message
                if (role == "EventOrganizer")
                {
                    TempData["AccountCreatedMessage"] = "Event Organizer account created successfully!";
                }
                else
                {
                    TempData["AccountCreatedMessage"] = "User account created successfully!";
                }

                return RedirectToAction("Login", "Account"); // User will login next
            }


            // Handle ASP.NET Identity errors (e.g., duplicate email/username)
            foreach (var error in result.Errors)
            {
                // Filter duplicate "username/email taken" messages
                if (error.Description.Contains("User name") || error.Description.Contains("Username"))
                {
                    // Skip the username message since it's redundant
                    continue;
                }

                if (error.Description.Contains("Email") && error.Description.Contains("taken"))
                {
                    // Show a cleaner, user-friendly message
                    ModelState.AddModelError("Email", "This email is already registered. Please use a different email.");
                }
                else
                {
                    // Add any other type of error as normal
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }


            return View(model);
        }





        [HttpGet]
        public IActionResult VerifyEmail()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByNameAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError("", "User not found!");
                return View(model);
            }
            else
            {
                return RedirectToAction("ChangePassword", "Account", new { username = user.UserName });
            }
        }
        [HttpGet]
        public IActionResult ChangePassword(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("VerifyEmail", "Account");
            }

            return View(new ChangePasswordViewModel { Email = username });
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Something went wrong");
                return View(model);
            }

            var user = await userManager.FindByNameAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "User not found!");
                return View(model);
            }

            var result = await userManager.RemovePasswordAsync(user);
            if (result.Succeeded)
            {
                result = await userManager.AddPasswordAsync(user, model.NewPassword);
                return RedirectToAction("Login", "Account");
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return View(model);
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCard(AddCardViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fix the errors in the form.";
                return RedirectToAction("EditProfile");
            }

            var user = await userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var newCard = new SavedCard
            {
                UserId = user.Id,
                CardHolderName = model.CardHolderName,
                Last4Digits = model.CardNumber.Substring(model.CardNumber.Length - 4),
                Expiry = model.Expiry,
                CardToken = Guid.NewGuid().ToString(),
                IsDefault = false
            };

            _context.SavedCards.Add(newCard);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Card added successfully!";
            return RedirectToAction("EditProfile");
        }


        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCard(int cardId)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var card = await _context.SavedCards.FirstOrDefaultAsync(c => c.Id == cardId && c.UserId == user.Id);
            if (card != null)
            {
                _context.SavedCards.Remove(card);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Card deleted successfully!";
            }

            return RedirectToAction("EditProfile");
        }

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var userProfile = await _context.UserProfile.FirstOrDefaultAsync(up => up.Id == user.Id);

            var model = new ProfileViewModel
            {
                Id = user.Id,
                Name = user.FullName,
                Email = user.Email,
                Gender = userProfile?.Gender ?? "",
                Address = userProfile?.Address ?? "",
                IdentityCard = userProfile?.IdentityCard ?? "",
                DateOfBirth = userProfile?.DateOfBirth,
                ProfilePicture = userProfile?.ProfilePicture,
                SavedCards = await _context.SavedCards
                    .Where(c => c.UserId == user.Id)
                    .ToListAsync()
            };

            return View(model);
        }


        // GET: EditProfile
        [Authorize]
        public async Task<IActionResult> EditProfile()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var userProfile = await _context.UserProfile.FirstOrDefaultAsync(up => up.Id == user.Id);

            var model = new ProfileViewModel
            {
                Id = user.Id,
                Name = user.FullName,
                Email = user.Email,
                Gender = userProfile?.Gender ?? "",
                Address = userProfile?.Address ?? "",
                IdentityCard = userProfile?.IdentityCard ?? "",
                DateOfBirth = userProfile?.DateOfBirth,
                ProfilePicture = userProfile?.ProfilePicture,
                SavedCards = await _context.SavedCards
                    .Where(c => c.UserId == user.Id)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(ProfileViewModel model, IFormFile? ProfileImageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            try
            {
                // 1️⃣ Update Identity user
                user.FullName = model.Name;

                if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
                {
                    // Check if email is already taken
                    var existingUser = await userManager.FindByEmailAsync(model.Email);
                    if (existingUser != null && existingUser.Id != user.Id)
                    {
                        ModelState.AddModelError("Email", "This email is already taken by another account.");
                        return View(model);
                    }

                    var setEmailResult = await userManager.SetEmailAsync(user, model.Email);
                    var setUserNameResult = await userManager.SetUserNameAsync(user, model.Email);

                    if (!setEmailResult.Succeeded || !setUserNameResult.Succeeded)
                    {
                        foreach (var error in setEmailResult.Errors.Concat(setUserNameResult.Errors))
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }
                        return View(model);
                    }
                }

                var updateResult = await userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }

                // 2️⃣ Update UserProfile table
                var userProfile = await _context.UserProfile.FirstOrDefaultAsync(up => up.Id == user.Id);
                if (userProfile == null)
                {
                    userProfile = new UserProfile { Id = user.Id };
                    _context.UserProfile.Add(userProfile);
                }

                userProfile.Gender = model.Gender;
                userProfile.Address = model.Address;
                userProfile.IdentityCard = model.IdentityCard;
                userProfile.DateOfBirth = model.DateOfBirth;

                // 3️⃣ Handle image upload
                if (ProfileImageFile != null && ProfileImageFile.Length > 0)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(ProfileImageFile.FileName);
                    var folderPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "Profile");
                    Directory.CreateDirectory(folderPath);

                    var filePath = Path.Combine(folderPath, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await ProfileImageFile.CopyToAsync(stream);
                    }

                    userProfile.ProfilePicture = "/images/Profile/" + fileName;
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Profile updated successfully!";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Unexpected error: {ex.Message}");
                return View(model);
            }
        }

    }
}

  
 