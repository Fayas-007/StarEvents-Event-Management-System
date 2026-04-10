using System;
using System.ComponentModel.DataAnnotations;

namespace StarEvents.ViewModels
{
    public class EditUserViewModel
    {
        public string Id { get; set; }

        [StringLength(100, MinimumLength = 3, ErrorMessage = "Full Name must be between 3 and 100 characters.")]
        [Display(Name = "Full Name")]
        public string? FullName { get; set; }

        [EmailAddress(ErrorMessage = "Invalid Email Address.")]
        public string? Email { get; set; }

        public string? Role { get; set; }

        // UserProfile fields
        public string? Gender { get; set; }

        [StringLength(200, MinimumLength = 5, ErrorMessage = "Address must be between 5 and 200 characters.")]
        public string? Address { get; set; }

        [Display(Name = "Identity Card Number")]
        [RegularExpression(@"^[0-9A-Za-z]{12}$", ErrorMessage = "Identity Card must be exactly 12 characters (numbers and letters).")]
        public string? IdentityCard { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        [CustomValidation(typeof(EditUserViewModel), nameof(ValidateDateOfBirth))]
        public DateTime? DateOfBirth { get; set; }

        // Custom validator for DOB (only validate if value is provided)
        public static ValidationResult? ValidateDateOfBirth(DateTime? dob, ValidationContext context)
        {
            if (!dob.HasValue)
                return ValidationResult.Success;

            var age = DateTime.Today.Year - dob.Value.Year;
            if (dob.Value.Date > DateTime.Today.AddYears(-age)) age--;

            return age >= 18
                ? ValidationResult.Success
                : new ValidationResult("User must be at least 18 years old.");
        }
    }
}
