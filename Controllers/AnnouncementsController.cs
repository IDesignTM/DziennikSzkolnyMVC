using DziennikSzkolnyMVC.Data;
using DziennikSzkolnyMVC.Models;
using DziennikSzkolnyMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DziennikSzkolnyMVC.Controllers;

[Authorize(Roles = "Nauczyciel")]
public class AnnouncementsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AnnouncementsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var list = await _context.Announcements
            .Include(a => a.SchoolClass)
            .Where(a => a.SchoolClass!.TutorId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        
        ViewBag.HasClasses = await _context.SchoolClasses.AnyAsync(c => c.TutorId == userId);
        return View(list);
    }

    public async Task<IActionResult> Create()
    {
        await LoadClassesAsync();
        return View(new AnnouncementViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AnnouncementViewModel model)
    {
        var userId = _userManager.GetUserId(User);

        if (model.SchoolClassId != null &&
            !await _context.SchoolClasses.AnyAsync(c => c.Id == model.SchoolClassId && c.TutorId == userId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await LoadClassesAsync();
            return View(model);
        }

        _context.Announcements.Add(new Announcement
        {
            Title = model.Title,
            Content = model.Content,
            CreatedAt = DateTime.Now,
            AuthorId = userId,
            SchoolClassId = model.SchoolClassId!.Value
        });
        await _context.SaveChangesAsync();

        TempData["Message"] = "Dodano ogłoszenie";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User);
        var announcement = await _context.Announcements
            .FirstOrDefaultAsync(a => a.Id == id && a.AuthorId == userId);
        if (announcement == null) return NotFound();
        
        _context.Announcements.Remove(announcement);
        await _context.SaveChangesAsync();
        
        TempData["Message"] = "Usunięto ogłoszenie";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadClassesAsync()
    {
        var userId = _userManager.GetUserId(User);
        var classes = await _context.SchoolClasses
            .Where(c => c.TutorId == userId)
            .OrderBy(c => c.Name)
            .ToListAsync();
        ViewBag.Classes = classes.Select(c => new SelectListItem($"{c.Name} ({c.SchoolYear})", c.Id.ToString())).ToList();
    }
}