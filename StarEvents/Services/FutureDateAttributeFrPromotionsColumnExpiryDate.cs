using System;
using System.ComponentModel.DataAnnotations;

namespace StarEvents.Models
{
    public class FutureDateAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is DateTime dateValue)
            {
                // Only future dates (tomorrow or later) are allowed
                if (dateValue <= DateTime.Today)
                {
                    return new ValidationResult(ErrorMessage ?? "Expiry date must be a future date (tomorrow or later).");
                }
            }
            return ValidationResult.Success;
        }
    }
}
