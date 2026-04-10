using System.ComponentModel.DataAnnotations;

public class AddCardViewModel
{
    [Required(ErrorMessage = "Card Holder Name is required")]
    [StringLength(50, ErrorMessage = "Card Holder Name can't exceed 50 characters")]
    public string CardHolderName { get; set; }

    [Required(ErrorMessage = "Card Number is required")]
    [RegularExpression(@"^\d{16}$", ErrorMessage = "Card Number must be 16 digits")]
    public string CardNumber { get; set; }

    [Required(ErrorMessage = "Expiry is required")]
    [RegularExpression(@"^(0[1-9]|1[0-2])\/([0-9]{2})$", ErrorMessage = "Expiry must be in MM/YY format")]
    public string Expiry { get; set; }

    [Required(ErrorMessage = "CVV is required")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "CVV must be 3 digits")]
    public string CVV { get; set; }
}
