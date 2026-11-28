using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Student.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Infrastructure.Filters;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = nameof(UserRole.Student))]
[RequireKvkkApproval]
public class HomeController(AppDbContext db, SystemSettingService settingService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var studentId = User.GetStudentId()!.Value;
        var setting = await settingService.GetOrCreateAsync();

        var student = await db.Students
            .Where(s => s.Id == studentId)
            .Select(s => new
            {
                s.CurrentAdvisorId,
                Model = new StudentDashboardViewModel
                {
                    FullName = s.FirstName + " " + s.LastName,
                    StudentNumber = s.StudentNumber,
                    FacultyName = s.Department.Parent != null ? s.Department.Parent.Name : "Teknoloji Fakültesi",
                    DepartmentName = s.Department.Name,
                    ClassYear = s.ClassYear,
                    EducationType = s.EducationType,
                    Gpa = s.Gpa,
                    CanGraduate = s.CanGraduate,
                    AdvisorName = s.CurrentAdvisor != null
                        ? (s.CurrentAdvisor.Title != null ? s.CurrentAdvisor.Title + " " : "") + s.CurrentAdvisor.User.FullName
                        : null,
                    AdvisorEmail = s.CurrentAdvisor != null ? s.CurrentAdvisor.User.Email : null,
                    PhotoPath = s.PersonalInfo != null ? s.PersonalInfo.PhotoPath : null,
                    FormCompletedAt = s.FormCompletedAt,
                    LastUpdatedAt = s.PersonalInfo != null ? s.PersonalInfo.UpdatedAt ?? s.PersonalInfo.CreatedAt : null
                }
            })
            .FirstAsync();

        var model = student.Model;
        model.Setting = setting;

        if (student.CurrentAdvisorId.HasValue)
        {
            model.Announcements = await db.AdvisorAnnouncements
                .Where(a => a.AdvisorId == student.CurrentAdvisorId.Value
                    && a.IsActive
                    && (a.TargetStudentId == null || a.TargetStudentId == studentId))
                .OrderByDescending(a => a.TargetStudentId != null)
                .ThenByDescending(a => a.CreatedAt)
                .Take(10)
                .Select(a => new StudentAnnouncementItem
                {
                    Title = a.Title,
                    Content = a.Content,
                    IsPersonal = a.TargetStudentId == studentId,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();
        }

        return View(model);
    }
}
