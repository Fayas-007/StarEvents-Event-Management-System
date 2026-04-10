using StarEvents.Models;
using System;
using System.ComponentModel.DataAnnotations;

namespace StarEvents.ViewModels
{
    public class ProfileViewModel
    {
        public string Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; }

        [Required, EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Gender is required")]
        [RegularExpression("Male|Female|Non-Binary|Agender|Genderfluid|Bigender",
            ErrorMessage = "Gender must be one of the allowed values.")]
        public string Gender { get; set; }

        public string Address { get; set; }

        [Required(ErrorMessage = "Identity Card is required")]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Identity Card must be exactly 12 characters")]
        public string IdentityCard { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        public string ProfilePicture { get; set; } = string.Empty;
        public List<SavedCard>? SavedCards { get; set; }
    }
}
