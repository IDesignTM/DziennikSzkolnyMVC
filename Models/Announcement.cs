namespace DziennikSzkolnyMVC.Models;

public class Announcement
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    
    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser? Author { get; set; }
    
    public int SchoolClassId { get; set; }
    public SchoolClass? SchoolClass { get; set; }
}