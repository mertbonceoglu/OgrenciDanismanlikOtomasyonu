using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Infrastructure.Filters;

/// <summary>
/// Öğrenci, güncel KVKK metnini onaylamadıysa KVKK onay sayfasına yönlendirilir.
/// Kullanım: Öğrenci controller'larının üzerine [RequireKvkkApproval] yazılır.
/// </summary>
public class RequireKvkkApprovalAttribute() : TypeFilterAttribute(typeof(RequireKvkkApprovalFilter));

public class RequireKvkkApprovalFilter(AppDbContext db, IOptions<KvkkOptions> kvkk) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var studentId = context.HttpContext.User.GetStudentId();
        if (studentId is not null)
        {
            var approvedVersion = await db.Students
                .Where(s => s.Id == studentId)
                .Select(s => s.KvkkVersion)
                .FirstOrDefaultAsync();

            if (approvedVersion != kvkk.Value.Version)
            {
                context.Result = new RedirectToActionResult("Index", "Kvkk", new { area = "Student" });
                return;
            }
        }

        await next();
    }
}
