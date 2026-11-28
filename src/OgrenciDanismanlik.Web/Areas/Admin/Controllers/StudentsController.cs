using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Admin.Controllers;

/// <summary>
/// Bölüm Başkanı öğrencileri filtreler; form, burs puanı ve danışmanlık geçmişini salt-okunur inceler.
/// Danışman-öğrenci görüşme notları gizlilik gereği bölüm başkanına gösterilmez.
/// </summary>
[Area("Admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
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
        var (items, totalCount, setting) = await queryService.QueryAsync(filter, restrictToAdvisorId: null, paginate: true);
        var pageSize = filter.PageSize is 15 or 20 or 50 or 100 ? filter.PageSize : 20;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var currentPage = Math.Clamp(filter.Page < 1 ? 1 : filter.Page, 1, totalPages);

        ViewBag.Filter = filter;
        ViewBag.Setting = setting;
        ViewBag.TotalCount = totalCount;
        ViewBag.CurrentPage = currentPage;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalPages = totalPages;
        ViewBag.Advisors = await db.Advisors
            .Include(a => a.User)
            .Where(a => a.User.IsActive)
            .OrderBy(a => a.RegistryNumber)
            .AsNoTracking()
            .ToListAsync();

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel([FromQuery] StudentFilterModel filter)
    {
        var (items, _, setting) = await queryService.QueryAsync(filter, restrictToAdvisorId: null, paginate: false);
        var bytes = excelService.ExportStudents(items, setting, filter, includeAdvisorColumn: true);
        var fileName = $"Bolum_Ogrenci_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id, int tab = 1)
    {
        var student = await db.Students
            .Include(s => s.Department).ThenInclude(d => d.Parent)
            .Include(s => s.CurrentAdvisor).ThenInclude(a => a!.User)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .Include(s => s.AdvisorAssignments).ThenInclude(a => a.Advisor).ThenInclude(a => a.User)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student is null)
            return NotFound("Öğrenci kaydı bulunamadı.");

        var setting = await settingService.GetOrCreateAsync();
        ViewBag.Evaluation = scoringService.Evaluate(student, setting);
        ViewBag.InitialTab = tab is >= 1 and <= 3 ? tab : 1;
        return View(student);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadFormPdf(int id)
    {
        var student = await db.Students
            .Include(s => s.Department).ThenInclude(d => d.Parent)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student is null)
            return NotFound();

        var pdfBytes = pdfService.GenerateOfficialFormPdf(student);
        return File(pdfBytes, "application/pdf", $"Ogrenci_Bilgi_Formu_{student.StudentNumber}.pdf");
    }
}
