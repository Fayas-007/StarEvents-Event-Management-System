using StarEvents.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StarEvents.Models
{
    public class Tickets
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual EventModel Event { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Price must be positive")]
        public decimal Price { get; set; }

        public string Status { get; set; } = "Pending";

        [Required]
        public string QRCodeData { get; set; } = string.Empty;

        public string? QRCodeImagePath { get; set; }

        // Seat-based ticket, optional
        public int? SeatId { get; set; }
        [ForeignKey("SeatId")]
        public virtual Seat? Seat { get; set; }


        public bool IsDeleted { get; set; } = false;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
