using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StarEvents.Models
{
    public class Promotion
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string DiscountCode { get; set; } = string.Empty;

        [Required]
        [Range(0, 100)]
        public double Percentage { get; set; }

        [Required]
        [FutureDate(ErrorMessage = "Expiry date must be a future date (tomorrow or later).")]
        public DateTime ExpiryDate { get; set; }

        // Optional FK to Event
        public int? EventId { get; set; }

        [ForeignKey("EventId")]
        public EventModel? Event { get; set; }

        public string? CreatedById { get; set; }

        // Soft delete fields
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; } = null;
    }
}
