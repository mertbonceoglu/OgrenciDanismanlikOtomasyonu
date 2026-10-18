using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Student.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Infrastructure.Filters;

namespace OgrenciDanismanlik.Web.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = nameof(UserRole.Student))]
[RequireKvkkApproval]
public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var studentId = User.GetStudentId()!.Value;

        var model = await db.Students
            .Where(s => s.Id == studentId)
            .Select(s => new StudentDashboardViewModel
            {
                FullName = s.FirstName + " " + s.LastName,
                StudentNumber = s.StudentNumber,
                DepartmentName = s.Department.Name,
                ClassYear = s.ClassYear,
                EducationType = s.EducationType,
                Gpa = s.Gpa,
                AdvisorName = s.CurrentAdvisor != null
                    ? (s.CurrentAdvisor.Title != null ? s.CurrentAdvisor.Title + " " : "") + s.CurrentAdvisor.User.FullName
                    : null,
                AdvisorEmail = s.CurrentAdvisor != null ? s.CurrentAdvisor.User.Email : null,
                PhotoPath = s.PersonalInfo != null ? s.PersonalInfo.PhotoPath : null,
                FormCompletedAt = s.FormCompletedAt,
                LastUpdatedAt = s.PersonalInfo != null ? s.PersonalInfo.UpdatedAt ?? s.PersonalInfo.CreatedAt : null
            })
            .FirstAsync();

        return View(model);
    }
}
