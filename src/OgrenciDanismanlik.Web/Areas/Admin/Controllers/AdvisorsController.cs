using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Admin.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Admin.Controllers;

/// <summary>
/// Bölüm Başkanı danışmanları yalnızca salt-okunur görüntüler;
/// danışman ekleme/düzenleme/silme işlemleri okul web servisi üzerinden gelir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdvisorsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var advisors = await db.Advisors
            .Include(a => a.User)
            .Include(a => a.Department)
            .Include(a => a.Students)
            .OrderBy(a => a.RegistryNumber)
            .AsNoTracking()
            .ToListAsync();

        var rows = advisors.Select(a =>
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

        return View(rows);
    }
}
