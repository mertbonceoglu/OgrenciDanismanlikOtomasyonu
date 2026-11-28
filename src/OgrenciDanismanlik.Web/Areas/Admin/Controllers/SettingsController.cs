using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Admin.Controllers;

/// <summary>
/// Bölüm Başkanının yalnızca aktif öğretim yılı, dönem tarihleri ve
/// yıllık net asgari ücreti güncellediği ekran. Puanlama dilimleri sabittir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class SettingsController(
    AppDbContext db,
    SystemSettingService settingService,
    ScholarshipScoringService scoringService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var setting = await settingService.GetOrCreateAsync();
        ViewBag.Brackets = scoringService.BuildIncomeBrackets(setting);
        return View(setting);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(
        string academicYear,
        string semesterName,
        DateOnly semesterStartDate,
        DateOnly semesterEndDate,
        decimal netMinimumWage)
    {
        if (netMinimumWage <= 0)
        {
            TempData["Error"] = "Net asgari ücret 0'dan büyük olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var setting = await settingService.GetOrCreateAsync();
        setting.AcademicYear = string.IsNullOrWhiteSpace(academicYear) ? setting.AcademicYear : academicYear.Trim();
        setting.SemesterName = string.IsNullOrWhiteSpace(semesterName) ? setting.SemesterName : semesterName.Trim();
        setting.SemesterStartDate = semesterStartDate;
        setting.SemesterEndDate = semesterEndDate;
        setting.NetMinimumWage = netMinimumWage;

        await db.SaveChangesAsync();
        TempData["Success"] = "Dönem bilgileri ve net asgari ücret güncellendi. Tüm burs aralıkları otomatik yeniden hesaplandı.";
        return RedirectToAction(nameof(Index));
    }
}
