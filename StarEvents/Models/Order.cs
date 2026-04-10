using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StarEvents.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public virtual EventModel Event { get; set; }

        [Required]
        public decimal Amount { get; set; }

        public string PaymentStatus { get; set; } = "Pending";

        public string? TransactionId { get; set; }
    }
}
