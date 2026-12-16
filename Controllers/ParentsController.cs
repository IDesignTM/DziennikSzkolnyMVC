using DziennikSzkolnyMVC.Data;
using DziennikSzkolnyMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DziennikSzkolnyMVC.Controllers;

[Authorize(Roles = "Admin")]
public class ParentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    
    public ParentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var parents = (await _userManager.GetUsersInRoleAsync("Rodzic"))
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ToList();

        ViewBag.ChildCounts = await _context.Users
            .Where(u => u.ParentId != null)
            .GroupBy(u => u.ParentId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key!, x => x.Count);
        
        return View(parents);
    }

    public async Task<IActionResult> Manage(string? id)
    {
        if (id == null) return NotFound();
        var parent = await _userManager.FindByIdAsync(id);
        if (parent == null || !await _userManager.IsInRoleAsync(parent, "Rodzic")) return NotFound();

        ViewBag.Children = await _context.Users
            .Where(u => u.ParentId == id)
            .Include(u => u.SchoolClass)
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .ToListAsync();

        var students = await _userManager.GetUsersInRoleAsync("Uczen");
        ViewBag.Available = students
            .Where(s => s.ParentId == null)
            .OrderBy(s => s.LastName)
            .Select(s => new SelectListItem($"{s.FirstName} {s.LastName} ({s.Email})", s.Id))
            .ToList();
        
        return View(parent);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddChild(string parentId, string studentId)
    {
        var parent = await _userManager.FindByIdAsync(parentId);
        if (parent == null || !await _userManager.IsInRoleAsync(parent, "Rodzic")) return NotFound();
        
        var student = string.IsNullOrEmpty(studentId) ? null : await _userManager.FindByIdAsync(studentId);
        if (student != null && student.ParentId == null && await _userManager.IsInRoleAsync(student, "Uczen"))
        {
            student.ParentId = parent.Id;
            await _userManager.UpdateAsync(student);
        }
        
        return RedirectToAction(nameof(Manage), new { id = parentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveChild(string parentId, string studentId)
    {
        var student = await _userManager.FindByIdAsync(studentId);
        if (student != null && student.ParentId == parentId)
        {
            student.ParentId = null;
            await _userManager.UpdateAsync(student);
        }
        
        return RedirectToAction(nameof(Manage), new { id = parentId });
    }
}