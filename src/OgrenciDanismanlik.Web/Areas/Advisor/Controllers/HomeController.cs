using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Advisor.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Controllers;

[Area("Advisor")]
[Authorize(Roles = nameof(UserRole.Advisor))]
public class HomeController(AppDbContext db) : Controller
{
    /// <summary>Danışmanın aktif öğrencileri ve yaklaşan hatırlatmaları.</summary>
    public async Task<IActionResult> Index(string? search)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var advisor = await db.Advisors
            .Include(a => a.User)
            .Include(a => a.Department)
            .FirstAsync(a => a.Id == advisorId);

        var query = db.Students.Where(s => s.CurrentAdvisorId == advisorId && s.Status == StudentStatus.Active);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.StudentNumber.Contains(term) || (s.FirstName + " " + s.LastName).Contains(term));
        }

        var students = await query
            .OrderBy(s => s.ClassYear).ThenBy(s => s.FirstName).ThenBy(s => s.LastName)
            .Select(s => new AdvisorStudentRow
            {
                Id = s.Id,
                StudentNumber = s.StudentNumber,
                FullName = s.FirstName + " " + s.LastName,
                DepartmentName = s.Department.Name,
                ClassYear = s.ClassYear,
                EducationType = s.EducationType,
                Gpa = s.Gpa,
                FormCompleted = s.FormCompletedAt != null,
                PhotoPath = s.PersonalInfo != null ? s.PersonalInfo.PhotoPath : null
            })
            .ToListAsync();

        var today = DateTime.Today;
        var reminders = await db.AdvisorNotes
            .Where(n => n.Student.CurrentAdvisorId == advisorId && n.ReminderDate != null && n.ReminderDate >= today)
            .OrderBy(n => n.ReminderDate)
            .Take(5)
            .Select(n => new ReminderRow
            {
                StudentId = n.StudentId,
                StudentName = n.Student.FirstName + " " + n.Student.LastName,
                Content = n.Content,
                ReminderDate = n.ReminderDate!.Value
            })
            .ToListAsync();

        return View(new AdvisorDashboardViewModel
        {
            AdvisorName = advisor.DisplayName,
            DepartmentName = advisor.Department.Name,
            Search = search,
            Students = students,
            UpcomingReminders = reminders
        });
    }
}
