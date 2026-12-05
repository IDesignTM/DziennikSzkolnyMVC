using System.ComponentModel.DataAnnotations;

namespace DziennikSzkolnyMVC.ViewModels;

public class ProfileViewModel
{
    [Required(ErrorMessage = "Imię jest wymagane")]
    [Display(Name = "Imie")]
    public string FirstName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Nazwisko jest wymagane")]
    [Display(Name = "Nazwisko")]
    public string LastName { get; set; } = string.Empty;
    
    [Phone(ErrorMessage = "Numer telefonu jest wymagane")]
    [Display(Name = "Numer telefonu")]
    public string? PhoneNumber { get; set; }
}