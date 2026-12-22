using System.Diagnostics;
using DziennikSzkolnyMVC.Data;
using Microsoft.AspNetCore.Mvc;
using DziennikSzkolnyMVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DziennikSzkolnyMVC.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _logger = logger;
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var announcements = new List<Announcement>();

        var user = User.Identity?.IsAuthenticated == true ? await _userManager.GetUserAsync(User) : null;
        if (user != null)
        {
            var query = _context.Announcements
                .Include(a => a.SchoolClass)
                .Include(a => a.Author)
                .AsQueryable();

            if (User.IsInRole("Admin"))
            {
                
            }
            else if (User.IsInRole("Rodzic"))
            {
                var classIds = await _context.Users
                    .Where(u => u.ParentId == user.Id && u.SchoolClassId != null)
                    .Select(u => u.SchoolClassId!.Value)
                    .ToListAsync();
                query = query.Where(a => classIds.Contains(a.SchoolClassId));
            }
            else if (User.IsInRole("Uczen"))
            {
                query = query.Where(a => a.SchoolClassId == user.SchoolClassId);
            }
            else if (User.IsInRole("Nauczyciel"))
            {
                query = query.Where(a => a.SchoolClass!.TutorId == user.Id);
            }
            else
            {
                query = query.Where(a => false);
            }

            announcements = await query.OrderByDescending(a => a.CreatedAt).Take(20).ToListAsync();
        }

        return View(announcements);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
