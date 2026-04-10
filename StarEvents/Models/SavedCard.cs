using System.ComponentModel.DataAnnotations;

namespace StarEvents.Models
{
    public class SavedCard
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }  // Link to user

        [Required, MaxLength(100)]
        public string CardHolderName { get; set; }

        [Required, MaxLength(4)]
        public string Last4Digits { get; set; } // Only last 4 digits

        public string Expiry { get; set; } // Optional, display only

        [Required]
        public string CardToken { get; set; } // Unique GUID for the card

        public bool IsDefault { get; set; } = false;
    }
}
