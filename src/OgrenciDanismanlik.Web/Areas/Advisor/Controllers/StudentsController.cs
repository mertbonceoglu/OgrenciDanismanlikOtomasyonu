using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Controllers;

[Area("Advisor")]
[Authorize(Roles = nameof(UserRole.Advisor))]
public class StudentsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Detail(int id)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var student = await db.Students
            .Include(s => s.Department)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.Notes).ThenInclude(n => n.Author).ThenInclude(a => a.User)
            .Include(s => s.AdvisorAssignments).ThenInclude(a => a.Advisor).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(s => s.Id == id && s.CurrentAdvisorId == advisorId);

        if (student == null)
            return NotFound("Öğrenci bulunamadı veya bu danışmana ait değil.");

        ViewBag.CurrentAdvisorId = advisorId;
        return View(student);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(int studentId, string content, DateTime? reminderDate)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var student = await db.Students
            .FirstOrDefaultAsync(s => s.Id == studentId && s.CurrentAdvisorId == advisorId);

        if (student == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Not içeriği boş olamaz.";
            return RedirectToAction(nameof(Detail), new { id = studentId });
        }

        var note = new AdvisorNote
        {
            StudentId = studentId,
            AuthorId = advisorId,
            Content = content.Trim(),
            ReminderDate = reminderDate
        };

        db.AdvisorNotes.Add(note);
        await db.SaveChangesAsync();

        TempData["Success"] = "Danışman notu başarıyla eklendi.";
        return RedirectToAction(nameof(Detail), new { id = studentId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteNote(int noteId, int studentId)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var note = await db.AdvisorNotes
            .FirstOrDefaultAsync(n => n.Id == noteId && n.AuthorId == advisorId && n.StudentId == studentId);

        if (note != null)
        {
            db.AdvisorNotes.Remove(note);
            await db.SaveChangesAsync();
            TempData["Success"] = "Not silindi.";
        }

        return RedirectToAction(nameof(Detail), new { id = studentId });
    }
}
