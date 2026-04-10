
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
 

namespace StarEvents.Models
{
    public class UserProfile
    {
        [Key]  // Marking UserId as the primary key
        public string Id { get; set; }  // Foreign key to the AspNetUsers table (IdentityUser)

        public string? Gender { get; set; }
        public string? Address { get; set; }
        public string? IdentityCard { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? ProfilePicture { get; set; }

        // Navigation property (optional)
     
        public Users User { get; set; }  // Reference to the Users table
                                         // If you want to explicitly define the relationship, use the [ForeignKey] attribute


    }
}
