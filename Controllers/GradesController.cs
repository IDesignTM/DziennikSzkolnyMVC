using DziennikSzkolnyMVC.Data;
using DziennikSzkolnyMVC.Models;
using DziennikSzkolnyMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DziennikSzkolnyMVC.Controllers;

[Authorize]
public class GradesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public GradesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }
    
    private Task<bool> TeachesAsync(string? teacherId, int classId, int subjectId) =>
        _context.Subjects.AnyAsync(s => s.Id == subjectId
                                        && s.Teachers.Any(t => t.Id == teacherId)
                                        && s.SchoolClasses.Any(c => c.Id == classId));
    
    [Authorize(Roles = "Nauczyciel")]
    public async Task<IActionResult> Index()
    {
        var teacherId = _userManager.GetUserId(User);
        var subjects = await _context.Subjects
            .Where(s => s.Teachers.Any(t => t.Id == teacherId))
            .Include(s => s.SchoolClasses)
            .ToListAsync();

        var items = subjects
            .SelectMany(s => s.SchoolClasses.Select(c =>
                new TeacherClassSubjectItem(c.Id, c.Name, s.Id, s.Name)))
            .OrderBy(i => i.ClassName).ThenBy(i => i.SubjectName)
            .ToList();

        return View(items);
    }
    
    [Authorize(Roles = "Nauczyciel")]
    public async Task<IActionResult> Students(int classId, int subjectId)
    {
        if (!await TeachesAsync(_userManager.GetUserId(User), classId, subjectId)) return Forbid();

        var schoolClass = await _context.SchoolClasses
            .Include(c => c.Students)
            .FirstOrDefaultAsync(c => c.Id == classId);
        var subject = await _context.Subjects.FindAsync(subjectId);
        if (schoolClass == null || subject == null) return NotFound();

        var studentIds = schoolClass.Students.Select(s => s.Id).ToList();
        var grades = await _context.Grades
            .Where(g => g.SubjectId == subjectId && studentIds.Contains(g.StudentId))
            .OrderBy(g => g.CreatedAt)
            .ToListAsync();

        var model = new StudentsGradesViewModel
        {
            ClassId = classId,
            ClassName = schoolClass.Name,
            SubjectId = subjectId,
            SubjectName = subject.Name,
            Rows = schoolClass.Students
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .Select(s => new StudentGradesRow
                {
                    Student = s,
                    Grades = grades.Where(g => g.StudentId == s.Id).ToList()
                })
                .ToList()
        };
        return View(model);
    }

    [Authorize(Roles = "Nauczyciel")]
    public async Task<IActionResult> Add(string studentId, int subjectId)
    {
        var student = await _userManager.FindByIdAsync(studentId);
        if (student?.SchoolClassId == null
            || !await TeachesAsync(_userManager.GetUserId(User), student.SchoolClassId.Value, subjectId))
            return Forbid();

        var subject = await _context.Subjects.FindAsync(subjectId);
        return View(new AddGradeViewModel
        {
            StudentId = student.Id,
            SubjectId = subjectId,
            StudentName = $"{student.FirstName} {student.LastName}",
            SubjectName = subject?.Name
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Nauczyciel")]
    public async Task<IActionResult> Add(AddGradeViewModel model)
    {
        var teacherId = _userManager.GetUserId(User)!;
        var student = await _userManager.FindByIdAsync(model.StudentId);
        if (student?.SchoolClassId == null
            || !await TeachesAsync(teacherId, student.SchoolClassId.Value, model.SubjectId))
            return Forbid();

        if (!ModelState.IsValid) return View(model);

        _context.Grades.Add(new Grade
        {
            Value = model.Value,
            Weight = model.Weight,
            Description = model.Description ?? string.Empty,
            CreatedAt = DateTime.Now,
            StudentId = student.Id,
            SubjectId = model.SubjectId,
            TeacherId = teacherId
        });
        await _context.SaveChangesAsync();

        TempData["Message"] = "Dodano ocenę.";
        return RedirectToAction(nameof(Students), new { classId = student.SchoolClassId, subjectId = model.SubjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Nauczyciel")]
    public async Task<IActionResult> DeleteGrade(int id)
    {
        var teacherId = _userManager.GetUserId(User);
        var grade = await _context.Grades.Include(g => g.Student)
            .FirstOrDefaultAsync(g => g.Id == id && g.TeacherId == teacherId);
        if (grade == null) return NotFound();

        var classId = grade.Student?.SchoolClassId;
        var subjectId = grade.SubjectId;
        _context.Grades.Remove(grade);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Usunięto ocenę.";
        if (classId == null) return RedirectToAction(nameof(Index));
        return RedirectToAction(nameof(Students), new { classId, subjectId });
    }
    
    [Authorize(Roles = "Nauczyciel,Uczen,Rodzic")]
    public async Task<IActionResult> Report(string? studentId, int? subjectId, DateTime? from, DateTime? to)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        var isTeacher = User.IsInRole("Nauczyciel");
        var isParent = User.IsInRole("Rodzic");

        List<Subject> subjects;
        List<ApplicationUser> students;
        if (isTeacher)
        {
            subjects = await _context.Subjects
                .Where(s => s.Teachers.Any(t => t.Id == user.Id))
                .Include(s => s.SchoolClasses)
                .OrderBy(s => s.Name)
                .ToListAsync();
            var classIds = subjects.SelectMany(s => s.SchoolClasses).Select(c => c.Id).Distinct().ToList();
            students = await _context.Users
                .Where(u => u.SchoolClassId != null && classIds.Contains(u.SchoolClassId.Value))
                .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
                .ToListAsync();
        }
        else if (isParent)
        {
            students = await _context.Users
                .Where(u => u.ParentId == user.Id)
                .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
                .ToListAsync();
            var classIds = students
                .Where(s => s.SchoolClassId != null)
                .Select(s => s.SchoolClassId!.Value)
                .Distinct().ToList();
            subjects = await _context.Subjects
                .Where(s => s.SchoolClasses.Any(c => classIds.Contains(c.Id)))
                .OrderBy(s => s.Name)
                .ToListAsync();
        }
        else
        {
            studentId = user.Id;
            subjects = await _context.Subjects
                .Where(s => s.SchoolClasses.Any(c => c.Id == user.SchoolClassId))
                .OrderBy(s => s.Name)
                .ToListAsync();
            students = new List<ApplicationUser> { user };
        }

        var allowedSubjectIds = subjects.Select(s => s.Id).ToList();
        var allowedStudentIds = students.Select(s => s.Id).ToList();

        var query = _context.Grades
            .Include(g => g.Student)
            .Include(g => g.Subject)
            .Where(g => allowedStudentIds.Contains(g.StudentId));
        
        if (isTeacher) query = query.Where(g => allowedSubjectIds.Contains(g.SubjectId));

        if (!string.IsNullOrEmpty(studentId))
        {
            if (!allowedStudentIds.Contains(studentId)) return Forbid();
            query = query.Where(g => g.StudentId == studentId);
        }
        if (subjectId != null) query = query.Where(g => g.SubjectId == subjectId);
        if (from != null) query = query.Where(g => g.CreatedAt >= from.Value.Date);
        if (to != null)
        {
            var end = to.Value.Date.AddDays(1);
            query = query.Where(g => g.CreatedAt < end);
        }

        var model = new ReportViewModel
        {
            IsTeacher = isTeacher,
            ShowStudents = isTeacher || isParent,
            StudentId = studentId,
            SubjectId = subjectId,
            From = from,
            To = to,
            Students = students
                .Select(s => new SelectListItem($"{s.FirstName} {s.LastName}", s.Id)).ToList(),
            Subjects = subjects
                .Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToList(),
            Grades = await query.OrderBy(g => g.CreatedAt).ToListAsync()
        };
        return View(model);
    }
}