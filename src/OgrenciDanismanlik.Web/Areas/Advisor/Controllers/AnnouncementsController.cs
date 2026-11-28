using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Controllers;

/// <summary>Danışmanın tüm aktif öğrencilerine yayınlayabileceği genel duyurular.</summary>
[Area("Advisor")]
[Authorize(Roles = nameof(UserRole.Advisor))]
public class AnnouncementsController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var announcements = await db.AdvisorAnnouncements
            .Where(a => a.AdvisorId == advisorId && a.IsActive && a.TargetStudentId == null)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return View(announcements);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string title, string content)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Başlık ve duyuru metni zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        db.AdvisorAnnouncements.Add(new AdvisorAnnouncement
        {
            AdvisorId = advisorId,
            TargetStudentId = null,
            Title = title.Trim(),
            Content = content.Trim(),
            IsActive = true
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Genel duyuru tüm aktif öğrencilerinize yayınlandı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var announcement = await db.AdvisorAnnouncements
            .FirstOrDefaultAsync(a => a.Id == id && a.AdvisorId == advisorId);

        if (announcement is not null)
        {
            announcement.IsActive = false;
            await db.SaveChangesAsync();
            TempData["Success"] = "Duyuru yayından kaldırıldı.";
        }

        return RedirectToAction(nameof(Index));
    }
}
