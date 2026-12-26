namespace DziennikSzkolnyMVC.Models;

public class SubjectFile
{
    public int Id { get; set; }

    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public string FileName { get; set; } = string.Empty;    // nazwa widoczna dla użytkownika
    public string StoredName { get; set; } = string.Empty;  // nazwa na dysku (GUID)
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime UploadedAt { get; set; }

    public string UploaderId { get; set; } = string.Empty;
    public ApplicationUser? Uploader { get; set; }
}