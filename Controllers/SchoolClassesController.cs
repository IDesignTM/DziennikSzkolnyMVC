using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DziennikSzkolnyMVC.Data;
using DziennikSzkolnyMVC.Models;
using DziennikSzkolnyMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.CodeAnalysis.Scripting.Hosting;

namespace DziennikSzkolnyMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SchoolClassesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SchoolClassesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: SchoolClasses
        public async Task<IActionResult> Index()
        {
            return View(await _context.SchoolClasses.ToListAsync());
        }

        // GET: SchoolClasses/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var schoolClass = await _context.SchoolClasses
                .Include(s => s.Students)
                .Include(s => s.Subjects)
                .Include(t => t.Tutor)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (schoolClass == null)
            {
                return NotFound();
            }

            return View(schoolClass);
        }

        // GET: SchoolClasses/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: SchoolClasses/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,SchoolYear")] SchoolClass schoolClass)
        {
            if (ModelState.IsValid)
            {
                _context.Add(schoolClass);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(schoolClass);
        }

        // GET: SchoolClasses/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var schoolClass = await _context.SchoolClasses.FindAsync(id);
            if (schoolClass == null)
            {
                return NotFound();
            }
            return View(schoolClass);
        }

        // POST: SchoolClasses/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,SchoolYear")] SchoolClass schoolClass)
        {
            if (id != schoolClass.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.SchoolClasses.FindAsync(id);
                    if (existing == null)
                    {
                        return NotFound();
                    }

                    existing.Name = schoolClass.Name;
                    existing.SchoolYear = schoolClass.SchoolYear;
                    
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SchoolClassExists(schoolClass.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            
            return View(schoolClass);
        }

        // GET: SchoolClasses/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var schoolClass = await _context.SchoolClasses
                .FirstOrDefaultAsync(m => m.Id == id);
            if (schoolClass == null)
            {
                return NotFound();
            }

            return View(schoolClass);
        }

        // POST: SchoolClasses/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var schoolClass = await _context.SchoolClasses
                .Include(s => s.Students)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (schoolClass != null)
            {
                _context.SchoolClasses.Remove(schoolClass);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SchoolClassExists(int id)
        {
            return _context.SchoolClasses.Any(e => e.Id == id);
        }

        public async Task<IActionResult> ManageStudents(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var schoolClass = await _context.SchoolClasses
                .Include(s => s.Students)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (schoolClass == null)
            {
                return NotFound();
            }
            
            var allStudentsInRole = await _userManager.GetUsersInRoleAsync("Uczen");

            var unassignedStudents = allStudentsInRole
                .Where(s => s.SchoolClassId == null)
                .Select(s => new SelectListItem
                {
                    Value = s.Id,
                    Text = $"{s.FirstName} {s.LastName} ({s.Email})"
                })
                .ToList();

            var viewModel = new ManageClassStudentsViewModel
            {
                ClassId = schoolClass.Id,
                ClassName = schoolClass.Name,
                SchoolYear = schoolClass.SchoolYear,
                AssignedStudents = schoolClass.Students.ToList(),
                AvailableStudents = unassignedStudents
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudentToClass(int classId, string studentId)
        {
            if (string.IsNullOrEmpty(studentId))
            {
                return RedirectToAction(nameof(ManageStudents), new {id = classId});
            }
            
            var student = await _userManager.FindByIdAsync(studentId);
            if (student != null)
            {
                student.SchoolClassId = classId;
                await _userManager.UpdateAsync(student);
            }
            
            return RedirectToAction(nameof(ManageStudents), new {id = classId});
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudentFromClass(int classId, string studentId)
        {
            var student = await _userManager.FindByIdAsync(studentId);
            if (student != null && student.SchoolClassId == classId)
            {
                student.SchoolClassId = null;
                await _userManager.UpdateAsync(student);
            }
            
            return RedirectToAction(nameof(ManageStudents), new {id = classId});
        }

        public async Task<IActionResult> ManageSubjects(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            
            var SchoolClass = await _context.SchoolClasses
                .Include(s => s.Subjects)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (SchoolClass == null)
            {
                return NotFound();
            }

            var assignedSubjectIds = SchoolClass.Subjects.Select(s => s.Id);
            
            var availableSubjects = await  _context.Subjects
                .Where(s => !assignedSubjectIds.Contains(s.Id))
                .Select(s=> new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToListAsync();

            var viewModel = new ManageClassSubjectsViewModel
            {
                ClassId = SchoolClass.Id,
                ClassName = SchoolClass.Name,
                SchoolYear = SchoolClass.SchoolYear,
                AssignedSubjects = SchoolClass.Subjects.ToList(),
                AvailableSubjects = availableSubjects
            };
            
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSubjectToClass(int classId, int? selectedSubjectId)
        {
            if (selectedSubjectId == null)
            {
                return RedirectToAction(nameof(ManageSubjects), new {id = classId});
            }
            
            var schoolClass = await _context.SchoolClasses
                .Include(s => s.Subjects)
                .FirstOrDefaultAsync(m => m.Id == classId);
            
            var subject = await _context.Subjects.FindAsync(selectedSubjectId);

            if (schoolClass != null && subject != null)
            {
                if (!schoolClass.Subjects.Any(s => s.Id == subject.Id))
                {
                    schoolClass.Subjects.Add(subject);
                    await _context.SaveChangesAsync();
                }
            }
            
            return RedirectToAction(nameof(ManageSubjects), new {id = classId});
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveSubjectFromClass(int classId, int subjectId)
        {
            var schoolClass = await _context.SchoolClasses
                .Include(s => s.Subjects)
                .FirstOrDefaultAsync(m => m.Id == classId);
            
            var subject = schoolClass?.Subjects.FirstOrDefault(s => s.Id == subjectId);

            if (schoolClass != null && subject != null)
            {
                schoolClass.Subjects.Remove(subject);
                await _context.SaveChangesAsync();
            }
            
            return RedirectToAction(nameof(ManageSubjects), new {id = classId});
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetTutor(int classId, string? tutorId)
        {
            var schoolClass = await _context.SchoolClasses.FindAsync(classId);
            if (schoolClass == null)
            {
                return NotFound();
            }

            if (string.IsNullOrEmpty(tutorId))
            {
                schoolClass.TutorId = null;
            }
            else
            {
                var teacher = await _userManager.FindByIdAsync(tutorId);
                if (teacher == null || !await _userManager.IsInRoleAsync(teacher, "Nauczyciel"))
                {
                    return BadRequest();
                }
                schoolClass.TutorId = teacher.Id;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new {id = classId});
        }

        public async Task<IActionResult> ManageTutor(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var schoolClass = await _context.SchoolClasses.FindAsync(id);
            if (schoolClass == null)
            {
                return NotFound();
            }

            var teachers = await _userManager.GetUsersInRoleAsync("Nauczyciel");
            ViewBag.Teachers = teachers
                .Select(t => new SelectListItem($"{t.FirstName} {t.LastName}", t.Id))
                .ToList();
            
            return View(schoolClass);
        }
    }
}
