using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Admin.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class HomeController(
    AppDbContext db,
    SystemSettingService settingService,
    ScholarshipScoringService scoringService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var setting = await settingService.GetOrCreateAsync();

        var activeStudents = await db.Students
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .Where(s => s.Status == StudentStatus.Active)
            .AsNoTracking()
            .ToListAsync();

        int totalActive = activeStudents.Count;
        int highNeedCount = 0;
        int specialCount = 0;

        foreach (var s in activeStudents)
        {
            var eval = scoringService.Evaluate(s, setting);
            if (eval.HasData && eval.TotalScore >= 60)
                highNeedCount++;

            if (s.HealthInfo?.HasDisability == true ||
                s.HealthInfo?.HasNonReportedIssue == true ||
                s.HealthInfo?.IsMartyrOrVeteranChild == true ||
                s.HealthInfo?.StayedInOrphanage == true)
            {
                specialCount++;
            }
        }

        var classDist = activeStudents
            .GroupBy(s => s.ClassYear)
            .OrderBy(g => g.Key)
            .Select(g => new ClassDistributionRow
            {
                ClassYear = g.Key,
                StudentCount = g.Count(),
                FormCompletedCount = g.Count(x => x.FormCompletedAt != null),
                CanGraduateCount = g.Count(x => x.CanGraduate),
                AverageGpa = g.Any(x => x.Gpa.HasValue)
                    ? Math.Round(g.Where(x => x.Gpa.HasValue).Average(x => x.Gpa!.Value), 2)
                    : null,
                Percentage = totalActive == 0 ? 0 : (int)Math.Round(100.0 * g.Count() / totalActive)
            })
            .ToList();

        var advisors = await db.Advisors
            .Include(a => a.User)
            .Include(a => a.Students)
            .Where(a => a.User.IsActive)
            .OrderBy(a => a.RegistryNumber)
            .AsNoTracking()
            .ToListAsync();

        var advisorRows = advisors.Select(a =>
        {
            var act = a.Students.Where(s => s.Status == StudentStatus.Active).ToList();
            return new AdvisorSummaryRow
            {
                AdvisorId = a.Id,
                RegistryNumber = a.RegistryNumber,
                DisplayName = a.DisplayName,
                Email = a.User.Email,
                PrimaryClassYear = act.GroupBy(s => s.ClassYear).OrderByDescending(g => g.Count()).Select(g => (int?)g.Key).FirstOrDefault(),
                ActiveStudentCount = act.Count,
                CanGraduateCount = act.Count(s => s.CanGraduate),
                FormCompletedCount = act.Count(s => s.FormCompletedAt != null)
            };
        }).ToList();

        var dept = await db.Units.FirstOrDefaultAsync(u => u.Type == UnitType.Department && u.IsActive);

        var model = new AdminDashboardViewModel
        {
            DepartmentName = dept?.Name ?? "Bilgisayar Mühendisliği",
            DepartmentCode = dept?.Code ?? setting.ActiveDepartmentCode,
            Setting = setting,
            ActiveStudentCount = totalActive,
            CanGraduateCount = activeStudents.Count(s => s.CanGraduate),
            FormCompletedCount = activeStudents.Count(s => s.FormCompletedAt != null),
            AdvisorCount = advisors.Count,
            HighNeedScholarshipCount = highNeedCount,
            SpecialConditionCount = specialCount,
            ClassDistribution = classDist,
            AdvisorSummaries = advisorRows
        };

        return View(model);
    }
}
