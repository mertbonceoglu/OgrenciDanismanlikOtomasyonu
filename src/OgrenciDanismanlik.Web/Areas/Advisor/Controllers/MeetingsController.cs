using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Controllers;

/// <summary>
/// Danışmanın kendi öğrencileriyle yaptığı görüşmeleri tek yerden ekleyip,
/// modal üzerinde detayını inceleyip güncelleyebileceği ve Excel'e aktarabileceği sayfa.
/// </summary>
[Area("Advisor")]
[Authorize(Roles = nameof(UserRole.Advisor))]
public class MeetingsController(AppDbContext db, ExcelExportService excelService) : Controller
{
    public async Task<IActionResult> Index(string? search, AdvisorNoteCategory? category, DateTime? fromDate, DateTime? toDate)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var notes = await BuildQuery(advisorId, search, category, fromDate, toDate).ToListAsync();

        ViewBag.CurrentAdvisorId = advisorId;
        ViewBag.Search = search;
        ViewBag.Category = category;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Students = await db.Students
            .Where(s => s.CurrentAdvisorId == advisorId && s.Status == StudentStatus.Active)
            .OrderBy(s => s.FirstName).ThenBy(s => s.LastName)
            .AsNoTracking()
            .ToListAsync();

        return View(notes);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int studentId, AdvisorNoteCategory category, string subject, string content, DateTime? meetingDate)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var advisor = await db.Advisors.Include(a => a.User).FirstAsync(a => a.Id == advisorId);

        var ownsStudent = await db.Students.AnyAsync(s => s.Id == studentId && s.CurrentAdvisorId == advisorId);
        if (!ownsStudent)
        {
            TempData["Error"] = "Seçilen öğrenci danışmanlık listenizde bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Görüşme konusu ve özeti zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        db.AdvisorNotes.Add(new AdvisorNote
        {
            StudentId = studentId,
            AuthorId = advisorId,
            AuthorName = advisor.DisplayName,
            Category = Enum.IsDefined(category) ? category : AdvisorNoteCategory.General,
            Subject = subject.Trim(),
            Content = content.Trim(),
            MeetingDate = meetingDate ?? DateTime.Now
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Görüşme kaydı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdvisorNoteCategory category, string subject, string content, DateTime? meetingDate)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var note = await db.AdvisorNotes.FirstOrDefaultAsync(n => n.Id == id && n.AuthorId == advisorId);

        if (note is null)
        {
            TempData["Error"] = "Yalnızca kendi eklediğiniz görüşme kayıtlarını düzenleyebilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Görüşme konusu ve özeti boş olamaz.";
            return RedirectToAction(nameof(Index));
        }

        note.Category = Enum.IsDefined(category) ? category : AdvisorNoteCategory.General;
        note.Subject = subject.Trim();
        note.Content = content.Trim();
        if (meetingDate.HasValue)
            note.MeetingDate = meetingDate.Value;

        await db.SaveChangesAsync();
        TempData["Success"] = "Görüşme kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var note = await db.AdvisorNotes.FirstOrDefaultAsync(n => n.Id == id && n.AuthorId == advisorId);

        if (note is not null)
        {
            db.AdvisorNotes.Remove(note);
            await db.SaveChangesAsync();
            TempData["Success"] = "Görüşme kaydı silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel(string? search, AdvisorNoteCategory? category, DateTime? fromDate, DateTime? toDate)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var notes = await BuildQuery(advisorId, search, category, fromDate, toDate).ToListAsync();
        var bytes = excelService.ExportMeetings(notes);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Gorusme_Kayitlarim_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    private IQueryable<AdvisorNote> BuildQuery(int advisorId, string? search, AdvisorNoteCategory? category, DateTime? fromDate, DateTime? toDate)
    {
        var query = db.AdvisorNotes
            .Include(n => n.Student)
            .Include(n => n.Author).ThenInclude(a => a.User)
            .Where(n => n.Student.CurrentAdvisorId == advisorId || n.AuthorId == advisorId)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(n =>
                n.Student.StudentNumber.Contains(term) ||
                (n.Student.FirstName + " " + n.Student.LastName).Contains(term) ||
                n.Subject.Contains(term) ||
                n.Content.Contains(term));
        }

        if (category.HasValue)
            query = query.Where(n => n.Category == category.Value);

        if (fromDate.HasValue)
            query = query.Where(n => n.MeetingDate >= fromDate.Value.Date);

        if (toDate.HasValue)
            query = query.Where(n => n.MeetingDate <= toDate.Value.Date.AddDays(1).AddTicks(-1));

        return query.OrderByDescending(n => n.MeetingDate);
    }
}
