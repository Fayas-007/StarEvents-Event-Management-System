using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StarEvents.Models
{
    public class Payment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EventId { get; set; }
        public EventModel Event { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        public decimal Amount { get; set; }

        public int? SavedCardId { get; set; }
        public SavedCard SavedCard { get; set; }

        public string Status { get; set; }
        public string TransactionId { get; set; }

        // Newly added properties
        public int? PromotionId { get; set; }
        public Promotion Promotion { get; set; }

        public int PointsUsed { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

}
