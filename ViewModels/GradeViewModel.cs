using System.ComponentModel.DataAnnotations;
using DziennikSzkolnyMVC.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DziennikSzkolnyMVC.ViewModels;

public static class GradeStats
{
    public static double? Average(IEnumerable<Grade> grades)
    {
        var list = grades.ToList();
        if (list.Count == 0) return null;
        return list.Sum(g => g.Value * g.Weight) / (double)list.Sum(g => g.Weight);
    }
}

public record TeacherClassSubjectItem(int ClassId, string ClassName, int SubjectId, string SubjectName);

public class StudentGradesRow
{
    public ApplicationUser Student { get; set; } = null!;
    public List<Grade> Grades { get; set; } = new();
    public double? Average => GradeStats.Average(Grades);
}

public class StudentsGradesViewModel
{
    public int ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public List<StudentGradesRow> Rows { get; set; } = new();
}

public class AddGradeViewModel
{
    public string StudentId { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public string? StudentName { get; set; }
    public string? SubjectName { get; set; }

    [Required(ErrorMessage = "Podaj ocenę")]
    [Range(1, 6, ErrorMessage = "Ocena musi być w przedziale od 1 do 6")]
    [Display(Name = "Ocena")]
    public int Value { get; set; }

    [Required(ErrorMessage = "Podaj wagę")]
    [Range(1, 10, ErrorMessage = "Waga musi być w przedziale od 1 do 10")]
    [Display(Name = "Waga")]
    public int Weight { get; set; } = 1;

    [StringLength(100)]
    [Display(Name = "Opis")]
    public string? Description { get; set; }
}

public class ReportViewModel
{
    public bool IsTeacher { get; set; }
    public List<SelectListItem> Students { get; set; } = new();
    public List<SelectListItem> Subjects { get; set; } = new();
    public string? StudentId { get; set; }
    public int? SubjectId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public List<Grade> Grades { get; set; } = new();
    public bool ShowStudents { get; set; }
}