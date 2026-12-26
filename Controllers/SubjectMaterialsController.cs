using DziennikSzkolnyMVC.Data;
using DziennikSzkolnyMVC.Models;
using DziennikSzkolnyMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DziennikSzkolnyMVC.Controllers;

[Authorize]
public class SubjectMaterialsController : Controller
{
    private const long MaxFileSize = 10 * 1024 * 1024;
    private static readonly string[] AllowedExtensions =
        { ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".txt", ".png", ".jpg", ".jpeg" };

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public SubjectMaterialsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _context = context;
        _userManager = userManager;
        _env = env;
    }

    private string UploadsPath => Path.Combine(_env.ContentRootPath, "App_Data", "uploads");
    
    private async Task<bool> CanEditAsync(int subjectId)
    {
        if (User.IsInRole("Admin")) return true;
        if (!User.IsInRole("Nauczyciel")) return false;
        var userId = _userManager.GetUserId(User);
        return await _context.Subjects.AnyAsync(s => s.Id == subjectId && s.Teachers.Any(t => t.Id == userId));
    }
    
    private async Task<bool> CanViewAsync(int subjectId)
    {
        if (await CanEditAsync(subjectId)) return true;
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return false;

        if (User.IsInRole("Uczen"))
        {
            return user.SchoolClassId != null
                   && await _context.Subjects.AnyAsync(s => s.Id == subjectId
                                                            && s.SchoolClasses.Any(c => c.Id == user.SchoolClassId));
        }

        if (User.IsInRole("Rodzic"))
        {
            var classIds = await ChildrenClassIdsAsync(user.Id);
            return await _context.Subjects.AnyAsync(s => s.Id == subjectId
                                                         && s.SchoolClasses.Any(c => classIds.Contains(c.Id)));
        }

        return false;
    }

    private Task<List<int>> ChildrenClassIdsAsync(string parentId) =>
        _context.Users
            .Where(u => u.ParentId == parentId && u.SchoolClassId != null)
            .Select(u => u.SchoolClassId!.Value)
            .Distinct()
            .ToListAsync();

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        IQueryable<Subject> query = _context.Subjects;
        if (User.IsInRole("Admin"))
        {
        }
        else if (User.IsInRole("Nauczyciel"))
        {
            query = query.Where(s => s.Teachers.Any(t => t.Id == user.Id));
        }
        else if (User.IsInRole("Uczen"))
        {
            query = query.Where(s => s.SchoolClasses.Any(c => c.Id == user.SchoolClassId));
        }
        else if (User.IsInRole("Rodzic"))
        {
            var classIds = await ChildrenClassIdsAsync(user.Id);
            query = query.Where(s => s.SchoolClasses.Any(c => classIds.Contains(c.Id)));
        }
        else
        {
            query = query.Where(s => false);
        }

        return View(await query.OrderBy(s => s.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        if (!await CanViewAsync(id)) return Forbid();

        var subject = await _context.Subjects.FindAsync(id);
        if (subject == null) return NotFound();

        return View(new SubjectMaterialsViewModel
        {
            Subject = subject,
            CanEdit = await CanEditAsync(id),
            Files = await _context.SubjectFiles
                .Include(f => f.Uploader)
                .Where(f => f.SubjectId == id)
                .OrderByDescending(f => f.UploadedAt)
                .ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCurriculum(int subjectId, string? curriculum)
    {
        if (!await CanEditAsync(subjectId)) return Forbid();

        var subject = await _context.Subjects.FindAsync(subjectId);
        if (subject == null) return NotFound();

        if (curriculum != null && curriculum.Length > 8000)
        {
            TempData["Error"] = "Treść kształcenia może mieć maksymalnie 8000 znaków.";
            return RedirectToAction(nameof(Details), new { id = subjectId });
        }

        subject.Curriculum = curriculum;
        await _context.SaveChangesAsync();

        TempData["Message"] = "Zapisano treść kształcenia.";
        return RedirectToAction(nameof(Details), new { id = subjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(int subjectId, IFormFile? file)
    {
        if (!await CanEditAsync(subjectId)) return Forbid();
        if (!await _context.Subjects.AnyAsync(s => s.Id == subjectId)) return NotFound();

        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Wybierz plik.";
            return RedirectToAction(nameof(Details), new { id = subjectId });
        }

        if (file.Length > MaxFileSize)
        {
            TempData["Error"] = "Plik jest za duży (maksymalnie 10 MB).";
            return RedirectToAction(nameof(Details), new { id = subjectId });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            TempData["Error"] = $"Niedozwolony typ pliku. Dozwolone: {string.Join(", ", AllowedExtensions)}";
            return RedirectToAction(nameof(Details), new { id = subjectId });
        }

        Directory.CreateDirectory(UploadsPath);
        var storedName = Guid.NewGuid().ToString("N") + extension;
        await using (var stream = System.IO.File.Create(Path.Combine(UploadsPath, storedName)))
        {
            await file.CopyToAsync(stream);
        }

        _context.SubjectFiles.Add(new SubjectFile
        {
            SubjectId = subjectId,
            FileName = Path.GetFileName(file.FileName),
            StoredName = storedName,
            ContentType = file.ContentType,
            Size = file.Length,
            UploadedAt = DateTime.Now,
            UploaderId = _userManager.GetUserId(User)!
        });
        await _context.SaveChangesAsync();

        TempData["Message"] = "Dodano plik.";
        return RedirectToAction(nameof(Details), new { id = subjectId });
    }

    public async Task<IActionResult> Download(int id)
    {
        var file = await _context.SubjectFiles.FindAsync(id);
        if (file == null) return NotFound();
        if (!await CanViewAsync(file.SubjectId)) return Forbid();

        var path = Path.Combine(UploadsPath, file.StoredName);
        if (!System.IO.File.Exists(path)) return NotFound();
        
        return PhysicalFile(path, "application/octet-stream", file.FileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFile(int id)
    {
        var file = await _context.SubjectFiles.FindAsync(id);
        if (file == null) return NotFound();
        if (!await CanEditAsync(file.SubjectId)) return Forbid();

        var subjectId = file.SubjectId;
        var path = Path.Combine(UploadsPath, file.StoredName);

        _context.SubjectFiles.Remove(file);
        await _context.SaveChangesAsync();
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);

        TempData["Message"] = "Usunięto plik.";
        return RedirectToAction(nameof(Details), new { id = subjectId });
    }
}