using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OgrenciDanismanlik.Web.Areas.Admin.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Integrations.Obis;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class HomeController(AppDbContext db, ObisSyncService syncService, IOptions<ObisOptions> obisOptions) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            ActiveStudentCount = await db.Students.CountAsync(s => s.Status == StudentStatus.Active),
            FormCompletedCount = await db.Students.CountAsync(s => s.Status == StudentStatus.Active && s.FormCompletedAt != null),
            AdvisorCount = await db.Advisors.CountAsync(a => a.User.IsActive),
            DepartmentCount = await db.Units.CountAsync(u => u.Type == UnitType.Department && u.IsActive),
            IsObisMock = obisOptions.Value.UseMock,
            RecentSyncs = await db.ObisSyncLogs.OrderByDescending(l => l.StartedAt).Take(8).ToListAsync()
        };
        return View(model);
    }

    /// <summary>"Şimdi Senkronize Et" butonu.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncNow()
    {
        var result = await syncService.SyncAllAsync(User.Identity!.Name!);

        if (result is null)
            TempData["Error"] = "Şu anda çalışan bir senkronizasyon var, lütfen biraz sonra tekrar deneyin.";
        else if (result.IsSuccess)
            TempData["Success"] = $"Senkronizasyon tamamlandı. Yeni: {result.CreatedCount}, danışmanı değişen: {result.AdvisorChangedCount}, pasife alınan: {result.DeactivatedCount}.";
        else
            TempData["Error"] = $"Senkronizasyon başarısız: {result.ErrorMessage}";

        return RedirectToAction(nameof(Index));
    }
}
