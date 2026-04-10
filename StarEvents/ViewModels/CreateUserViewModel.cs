using System;
using System.ComponentModel.DataAnnotations;

namespace StarEvents.ViewModels
{
    public class CreateUserViewModel
    {
        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        public string? Role { get; set; }

        public string? Gender { get; set; }  // Only dropdown Male/Female

        public string? Address { get; set; }
        public string? IdentityCard { get; set; }
        public DateTime? DateOfBirth { get; set; }
    }
}
