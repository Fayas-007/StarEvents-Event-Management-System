using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
namespace StarEvents.ViewModels
{
    public class EventViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required.")]
        public string Category { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required(ErrorMessage = "Date is required.")]
        public DateTime Date { get; set; }

        [Required(ErrorMessage = "Location is required.")]
        public string? Location { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Price must be non-negative.")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Ticket type is required.")]
        public string TicketType { get; set; } = string.Empty;

        // Seats info
        public int? Rows { get; set; }
        public int? SeatsPerRow { get; set; }
        public int GeneralTicketsAvailable { get; set; }

        // Computed property
        public int Capacity => ((Rows ?? 0) * (SeatsPerRow ?? 0)) + GeneralTicketsAvailable;

        // Organizer info
        public string OrganizerName { get; set; } = string.Empty;

        // ✅ Added for admin CreateEvent
        [Required(ErrorMessage = "Please select an event organizer.")]
        public string? OrganizerId { get; set; }

        // Soft-deletion
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        public IFormFile? EventImage { get; set; }
        public string? ExistingImagePath { get; set; }
    }
}
