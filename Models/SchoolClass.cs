using System.ComponentModel.DataAnnotations;

namespace DziennikSzkolnyMVC.Models;

public class SchoolClass
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Nazwa klasy jest wymagana")]
    [Display(Name = "Nazwa klasy")]
    public string Name { get; set; } = string.Empty;
    
    [Display(Name = "Rok szkolny")]
    public string SchoolYear { get; set; } = string.Empty;
    
    public string? TutorId { get; set; }
    public ApplicationUser? Tutor { get; set; }

    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
    public ICollection<ApplicationUser> Students { get; set; } = new List<ApplicationUser>();
    
}