using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StarEvents.Models;
using System.Reflection.Emit;

namespace StarEvents.data
{
    public class AppDbContext : IdentityDbContext<Users>
    {
        public AppDbContext(DbContextOptions options) : base(options)
        {
        }
        public DbSet<UserProfile> UserProfile { get; set; }
        public DbSet<EventModel> Events { get; set; }
        public DbSet<Tickets> Tickets { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<LoyaltyPoint> LoyaltyPoints { get; set; }
        public DbSet<Seat> Seats { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<SavedCard> SavedCards { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Decimal precision fix
            builder.Entity<EventModel>()
                .Property(e => e.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Tickets>()
                .Property(t => t.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Order>()
                .Property(o => o.Amount)
                .HasColumnType("decimal(18,2)");

            // Existing relationships
            builder.Entity<UserProfile>()
                .HasOne(up => up.User)
                .WithOne()
                .HasForeignKey<UserProfile>(up => up.Id)
                .OnDelete(DeleteBehavior.Cascade);

            //Deleting an event automaticaly deletes all tickets!
            builder.Entity<Tickets>()
                .HasOne(t => t.Event)
                .WithMany(e => e.Tickets)
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Tickets>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Order>()
                .HasOne(o => o.Event)
                .WithMany()
                .HasForeignKey(o => o.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LoyaltyPoint>()
                .HasOne(lp => lp.User)
                .WithMany()
                .HasForeignKey(lp => lp.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<Promotion>()
                .HasOne(p => p.Event)
                .WithMany(e => e.Promotions)
                .HasForeignKey(p => p.EventId)
                .OnDelete(DeleteBehavior.Cascade); // Only deletes promotions linked to the deleted event

            builder.Entity<Payment>()
          .Property(p => p.Amount)
          .HasPrecision(18, 2); // 18 digits total, 2 after decimal
        }

    }
}
