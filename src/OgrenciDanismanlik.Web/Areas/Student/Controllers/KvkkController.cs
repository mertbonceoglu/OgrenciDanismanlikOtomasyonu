using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Student.Controllers;

/// <summary>
/// KVKK aydınlatma metni ve açık rıza onayı.
/// Öğrenci onay vermeden öğrenci panelindeki diğer sayfalara erişemez ([RequireKvkkApproval]).
/// </summary>
[Area("Student")]
[Authorize(Roles = nameof(UserRole.Student))]
public class KvkkController(AppDbContext db, IOptions<KvkkOptions> kvkk) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        ViewData["KvkkVersion"] = kvkk.Value.Version;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(bool approveDisclosure, bool approveConsent)
    {
        if (!approveDisclosure || !approveConsent)
        {
            TempData["Error"] = "Devam edebilmek için her iki onay kutusunu da işaretlemelisiniz.";
            return RedirectToAction(nameof(Index));
        }

        var studentId = User.GetStudentId()!.Value;
        var student = await db.Students.FirstAsync(s => s.Id == studentId);
        student.KvkkApprovedAt = DateTime.Now;
        student.KvkkVersion = kvkk.Value.Version;
        await db.SaveChangesAsync();

        return RedirectToAction("Index", "Home", new { area = "Student" });
    }
}
