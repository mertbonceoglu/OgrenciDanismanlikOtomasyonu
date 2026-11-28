using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Advisor.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Controllers;

/// <summary>Danışman sade giriş anasayfası (öğrenci listesi StudentsController/Index'tedir).</summary>
[Area("Advisor")]
[Authorize(Roles = nameof(UserRole.Advisor))]
public class HomeController(AppDbContext db, SystemSettingService settingService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var advisor = await db.Advisors
            .Include(a => a.User)
            .Include(a => a.Department)
            .AsNoTracking()
            .FirstAsync(a => a.Id == advisorId);

        var setting = await settingService.GetOrCreateAsync();

        var activeStudents = await db.Students
            .Where(s => s.CurrentAdvisorId == advisorId && s.Status == StudentStatus.Active)
            .Select(s => new
            {
                s.ClassYear,
                s.CanGraduate,
                FormCompleted = s.FormCompletedAt != null
            })
            .ToListAsync();

        var classCounts = activeStudents
            .GroupBy(s => s.ClassYear)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => new AdvisorClassCountRow
            {
                ClassYear = g.Key,
                StudentCount = g.Count(),
                FormCompletedCount = g.Count(x => x.FormCompleted)
            })
            .ToList();

        var recentMeetings = await db.AdvisorNotes
            .Where(n => n.AuthorId == advisorId)
            .OrderByDescending(n => n.MeetingDate)
            .Take(5)
            .Select(n => new AdvisorRecentMeetingRow
            {
                Id = n.Id,
                StudentId = n.StudentId,
                StudentName = n.Student.FirstName + " " + n.Student.LastName,
                StudentNumber = n.Student.StudentNumber,
                Subject = n.Subject,
                MeetingDate = n.MeetingDate
            })
            .ToListAsync();

        var model = new AdvisorDashboardViewModel
        {
            AdvisorName = advisor.DisplayName,
            DepartmentName = advisor.Department.Name,
            Setting = setting,
            ActiveStudentCount = activeStudents.Count,
            FormCompletedCount = activeStudents.Count(s => s.FormCompleted),
            CanGraduateCount = activeStudents.Count(s => s.CanGraduate),
            MeetingCount = await db.AdvisorNotes.CountAsync(n => n.AuthorId == advisorId),
            ClassCounts = classCounts,
            RecentMeetings = recentMeetings
        };

        return View(model);
    }
}
