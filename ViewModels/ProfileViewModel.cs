using System.ComponentModel.DataAnnotations;

namespace DziennikSzkolnyMVC.ViewModels;

public class ProfileViewModel
{
    [Required(ErrorMessage = "Imię jest wymagane")]
    [Display(Name = "Imię")]
    public string FirstName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Nazwisko jest wymagane")]
    [Display(Name = "Nazwisko")]
    public string LastName { get; set; } = string.Empty;
    
    [Phone(ErrorMessage = "Niepoprawny numer telefonu")]
    [Display(Name = "Numer telefonu")]
    public string? PhoneNumber { get; set; }
}