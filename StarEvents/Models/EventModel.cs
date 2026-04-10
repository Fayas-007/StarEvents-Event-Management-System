using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StarEvents.Models
{
    public class EventModel
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        public string Title { get; set; } = string.Empty;


        [Required(ErrorMessage = "Category is required.")]
        public string Category { get; set; } = string.Empty;


        public string? Description { get; set; }

        [Required(ErrorMessage = "Date is required.")]
        public DateTime Date { get; set; }

        public string? Location { get; set; }

        [Required(ErrorMessage = "Price is required.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        public string? Image { get; set; } = string.Empty;
        public string? ImagePath { get; set; }

        [BindNever]
        public string OrganizerId { get; set; } = string.Empty;

        [ForeignKey("OrganizerId")]
        public virtual Users? Organizer { get; set; }

        // Reserved seats
        public int? Rows { get; set; }
        public int? SeatsPerRow { get; set; }

        // Computed property for total capacity (nullable safe)
        [NotMapped]
        public int Capacity => (Rows ?? 0) * (SeatsPerRow ?? 0) + GeneralTicketsAvailable;

        //ticket type

        [Required(ErrorMessage = "Ticket type is required.")]
        public string TicketType { get; set; } = string.Empty; // "Open", "Seat", or "Both"

        // General tickets
        public int GeneralTicketsAvailable { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public virtual ICollection<Seat> Seats { get; set; } = new List<Seat>();
        public virtual ICollection<Tickets> Tickets { get; set; } = new List<Tickets>();
        public virtual ICollection<Promotion> Promotions { get; set; } = new List<Promotion>();
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; } = null;
    }
}
