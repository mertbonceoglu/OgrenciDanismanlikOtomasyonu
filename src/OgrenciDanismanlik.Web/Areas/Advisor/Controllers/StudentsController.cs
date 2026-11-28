using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Advisor.Controllers;

[Area("Advisor")]
[Authorize(Roles = nameof(UserRole.Advisor))]
public class StudentsController(
    AppDbContext db,
    StudentQueryService queryService,
    SystemSettingService settingService,
    ScholarshipScoringService scoringService,
    ExcelExportService excelService,
    StudentFormPdfService pdfService) : Controller
{
    public async Task<IActionResult> Index([FromQuery] StudentFilterModel filter)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var (items, totalCount, setting) = await queryService.QueryAsync(filter, restrictToAdvisorId: advisorId, paginate: true);
        var pageSize = filter.PageSize is 15 or 20 or 50 or 100 ? filter.PageSize : 20;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var currentPage = Math.Clamp(filter.Page < 1 ? 1 : filter.Page, 1, totalPages);

        ViewBag.Filter = filter;
        ViewBag.Setting = setting;
        ViewBag.TotalCount = totalCount;
        ViewBag.CurrentPage = currentPage;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalPages = totalPages;
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel([FromQuery] StudentFilterModel filter)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var (items, _, setting) = await queryService.QueryAsync(filter, restrictToAdvisorId: advisorId, paginate: false);
        var bytes = excelService.ExportStudents(items, setting, filter, includeAdvisorColumn: false);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Danisman_Ogrenci_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    public async Task<IActionResult> Detail(int id, int tab = 1)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var student = await LoadAuthorizedStudentAsync(id, advisorId);
        if (student == null)
            return NotFound("Öğrenci bulunamadı veya danışmanlık yetkinizde değil.");

        var setting = await settingService.GetOrCreateAsync();
        ViewBag.Evaluation = scoringService.Evaluate(student, setting);
        ViewBag.CurrentAdvisorId = advisorId;
        ViewBag.InitialTab = tab is >= 1 and <= 4 ? tab : 1;
        return View(student);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadFormPdf(int id)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var student = await LoadAuthorizedStudentAsync(id, advisorId);
        if (student is null)
            return NotFound();

        var pdfBytes = pdfService.GenerateOfficialFormPdf(student);
        return File(pdfBytes, "application/pdf", $"Ogrenci_Bilgi_Formu_{student.StudentNumber}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> ExportNotesExcel(int id)
    {
        var advisorId = User.GetAdvisorId()!.Value;
        var student = await LoadAuthorizedStudentAsync(id, advisorId);
        if (student is null)
            return NotFound();

        var notes = student.Notes.OrderByDescending(n => n.MeetingDate).ToList();
        var bytes = excelService.ExportMeetings(notes);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Gorusmeler_{student.StudentNumber}_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(
        int studentId,
        AdvisorNoteCategory category,
        string subject,
        string content,
        DateTime? meetingDate)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var advisor = await db.Advisors.Include(a => a.User).FirstAsync(a => a.Id == advisorId);
        var student = await db.Students
            .FirstOrDefaultAsync(s => s.Id == studentId &&
                (s.CurrentAdvisorId == advisorId ||
                 (s.Status != StudentStatus.Active && s.AdvisorAssignments.Any(a => a.AdvisorId == advisorId))));

        if (student == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Görüşme konusu ve görüşme özeti boş olamaz.";
            return RedirectToAction(nameof(Detail), new { id = studentId, tab = 3 });
        }

        var note = new AdvisorNote
        {
            StudentId = studentId,
            AuthorId = advisorId,
            AuthorName = advisor.DisplayName,
            Category = Enum.IsDefined(category) ? category : AdvisorNoteCategory.General,
            Subject = subject.Trim(),
            Content = content.Trim(),
            MeetingDate = meetingDate ?? DateTime.Now
        };

        db.AdvisorNotes.Add(note);
        await db.SaveChangesAsync();

        TempData["Success"] = "Görüşme kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(Detail), new { id = studentId, tab = 3 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditNote(
        int noteId,
        int studentId,
        AdvisorNoteCategory category,
        string subject,
        string content,
        DateTime? meetingDate)
    {
        var advisorId = User.GetAdvisorId()!.Value;

        var note = await db.AdvisorNotes
            .FirstOrDefaultAsync(n => n.Id == noteId && n.AuthorId == advisorId && n.StudentId == studentId);

        if (note == null)
            return RedirectToAction(nameof(Detail), new { id = studentId, tab = 3 });

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(content))
        {
            TempData["Error"] = "Görüşme konusu ve içeriği boş olamaz.";
            return RedirectToAction(nameof(Detail), new { id = studentId, tab = 3 });
        }

        note.Category = Enum.IsDefined(category) ? category : AdvisorNoteCategory.General;
        note.Subject = subject.Trim();
        note.Content = content.Trim();
        if (meetingDate.HasValue)
            note.MeetingDate = meetingDate.Value;

        await db.SaveChangesAsync();
        TempData["Success"] = "Görüşme kaydı güncellendi.";

        return RedirectToAction(nameof(Detail), new { id = studentId, tab = 3 });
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
            TempData["Success"] = "Görüşme kaydı silindi.";
        }

        return RedirectToAction(nameof(Detail), new { id = studentId, tab = 3 });
    }

    private Task<Entities.Student?> LoadAuthorizedStudentAsync(int id, int advisorId) =>
        db.Students
            .Include(s => s.Department).ThenInclude(d => d.Parent)
            .Include(s => s.CurrentAdvisor).ThenInclude(a => a!.User)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .Include(s => s.Notes).ThenInclude(n => n.Author).ThenInclude(a => a.User)
            .Include(s => s.AdvisorAssignments).ThenInclude(a => a.Advisor).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(s => s.Id == id &&
                (s.CurrentAdvisorId == advisorId ||
                 (s.Status != StudentStatus.Active && s.AdvisorAssignments.Any(a => a.AdvisorId == advisorId))));
}
