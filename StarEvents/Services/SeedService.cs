using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StarEvents.data;
using StarEvents.Models;

namespace StarEvents.Services
{
    public class SeedService
    {
        public static async Task SeedDatabase(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Users>>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<SeedService>>();

            try
            {
                logger.LogInformation("Ensuring the database is up to date.");
                await context.Database.EnsureCreatedAsync();

                // 1️⃣ Seed Roles
                await AddRoleAsync(roleManager, "Admin");
                await AddRoleAsync(roleManager, "EventOrganizer");
                await AddRoleAsync(roleManager, "User");

                // 2️⃣ Seed Users
                var users = new List<Users>
                {
                    new Users { FullName="Admin User", UserName="admin@gmail.com", Email="admin@gmail.com", EmailConfirmed=true, SecurityStamp=Guid.NewGuid().ToString() },
                    new Users { FullName="Organizer User", UserName="organizer@gmail.com", Email="organizer@gmail.com", EmailConfirmed=true, SecurityStamp=Guid.NewGuid().ToString() },
                    new Users { FullName="Normal User", UserName="user@gmail.com", Email="user@gmail.com", EmailConfirmed=true, SecurityStamp=Guid.NewGuid().ToString() }
                };

                foreach (var user in users)
                {
                    var existingUser = await userManager.FindByEmailAsync(user.Email);
                    if (existingUser == null)
                    {
                        var result = await userManager.CreateAsync(user, "Test@123");
                        if (result.Succeeded)
                        {
                            if (user.Email == "admin@gmail.com") await userManager.AddToRoleAsync(user, "Admin");
                            else if (user.Email == "organizer@gmail.com") await userManager.AddToRoleAsync(user, "EventOrganizer");
                            else await userManager.AddToRoleAsync(user, "User");
                        }
                    }
                }
                await context.SaveChangesAsync();

                var adminUserId = (await userManager.FindByEmailAsync("admin@gmail.com")).Id;

                // 3️⃣ Seed Events + Seats + General Tickets
                var defaultEvents = new List<EventModel>
                {
                    new EventModel
                    {
                        Title = "Music Festival",
                        Description = "Annual music fest",
                        Date = DateTime.Now.AddDays(10),
                        Location = "Grand Hall",
                        Price = 7500,
                        OrganizerId = adminUserId,
                        Image = "/images/Events/music-festival.jpg",
                        Rows = 10,
                        SeatsPerRow = 20,
                        GeneralTicketsAvailable = 50,
                        Category = "Music"
                    },
                    new EventModel
                    {
                        Title = "Art Exhibition",
                        Description = "Modern art display",
                        Date = DateTime.Now.AddDays(20),
                        Location = "Open Air Theater",
                        Price = 6200,
                        OrganizerId = adminUserId,
                        Image = "/images/Events/art-exhibition.jpg",
                        Rows = 0,
                        SeatsPerRow = 0,
                        GeneralTicketsAvailable = 100,
                        Category = "Art"
                    },
                    new EventModel
                    {
                        Title = "Tech Meetup",
                        Description = "Networking event for developers",
                        Date = DateTime.Now.AddDays(15),
                        Location = "Community Center",
                        Price = 5400,
                        OrganizerId = adminUserId,
                        Image = "/images/Events/tech-meetup.jpg",
                        Rows = 5,
                        SeatsPerRow = 10,
                        GeneralTicketsAvailable = 20,
                        Category = "Festival"
                    }
                };

                foreach (var ev in defaultEvents)
                {
                    var existingEvent = await context.Events
                        .Include(e => e.Seats)
                        .FirstOrDefaultAsync(e => e.Title == ev.Title);

                    if (existingEvent == null)
                    {
                        // Add new event
                        context.Events.Add(ev);
                        await context.SaveChangesAsync();

                        if (ev.Rows > 0 && ev.SeatsPerRow > 0)
                            GenerateSeats(context, ev);
                    }
                    else
                    {
                        // Update existing event
                        existingEvent.Price = ev.Price;
                        existingEvent.GeneralTicketsAvailable = ev.GeneralTicketsAvailable;
                        existingEvent.Category = ev.Category; //  Update category

                        if ((existingEvent.Seats == null || !existingEvent.Seats.Any()) && ev.Rows > 0)
                            GenerateSeats(context, existingEvent);

                        await context.SaveChangesAsync();
                    }
                }

                // 4️⃣ Seed UserProfiles
                if (!context.UserProfile.Any())
                {
                    var allUsers = userManager.Users.ToList();
                    context.UserProfile.AddRange(
                        new UserProfile { Id = allUsers.First(u => u.Email == "admin@gmail.com").Id, Gender = "Male", DateOfBirth = new DateTime(1990, 1, 1), Address = "123 Admin Street", ProfilePicture = "/images/users/admin-profile.png" },
                        new UserProfile { Id = allUsers.First(u => u.Email == "organizer@gmail.com").Id, Gender = "Female", DateOfBirth = new DateTime(1992, 5, 20), Address = "456 Organizer Avenue", ProfilePicture = "/images/users/organizer-profile.jpg" },
                        new UserProfile { Id = allUsers.First(u => u.Email == "user@gmail.com").Id, Gender = "Male", DateOfBirth = new DateTime(1995, 11, 15), Address = "789 User Boulevard", ProfilePicture = "/images/users/user-profile.jpg" }
                    );
                    await context.SaveChangesAsync();
                }

                logger.LogInformation("Database seeding completed successfully.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while seeding the database.");
            }
        }

        private static void GenerateSeats(AppDbContext context, EventModel ev)
        {
            for (int r = 0; r < ev.Rows; r++)
            {
                char rowLetter = (char)('A' + r);
                for (int s = 1; s <= ev.SeatsPerRow; s++)
                {
                    context.Seats.Add(new Seat
                    {
                        EventId = ev.Id,
                        Row = rowLetter.ToString(),
                        Number = s,
                        IsBooked = false
                    });
                }
            }
            context.SaveChanges();
        }

        private static async Task AddRoleAsync(RoleManager<IdentityRole> roleManager, string roleName)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }
}
