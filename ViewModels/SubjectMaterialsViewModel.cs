using DziennikSzkolnyMVC.Models;

namespace DziennikSzkolnyMVC.ViewModels;

public class SubjectMaterialsViewModel
{
    public Subject Subject { get; set; } = null!;
    public bool CanEdit { get; set; }
    public List<SubjectFile> Files { get; set; } = new();
}