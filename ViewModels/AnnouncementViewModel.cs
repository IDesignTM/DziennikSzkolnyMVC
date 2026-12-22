using System.ComponentModel.DataAnnotations;

namespace DziennikSzkolnyMVC.ViewModels;

public class AnnouncementViewModel
{
    [Required(ErrorMessage= "Wybierz klasę")]
    [Display(Name = "Klasa")]
    public int? SchoolClassId { get; set; }
    
    [Required(ErrorMessage= "Podaj tytuł")]
    [StringLength(150)]
    [Display(Name = "Tytuł")]
    public string Title { get; set; } = string.Empty;
    
    [Required(ErrorMessage= "Wpisz treść")]
    [Display(Name = "Treść")]
    public string Content { get; set; } =  string.Empty;
    
}