using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace DziennikSzkolnyMVC.Models;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    
    public int? SchoolClassId { get; set; }
    
    [ForeignKey(("SchoolClassId"))]
    public SchoolClass? SchoolClass { get; set; }
    
    public ICollection<Subject> TaughtSubjects { get; set; } = new List<Subject>();
    
    public string? ParentId { get; set; }
    public ApplicationUser Parent { get; set; }
    public ICollection<ApplicationUser> Children { get; set; } = new List<ApplicationUser>();
}