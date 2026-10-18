using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace OgrenciDanismanlik.Web.Infrastructure.Filters;

/// <summary>
/// Şifresini değiştirmesi gereken kullanıcıyı (örn. ilk girişteki öğrenci)
/// şifre değiştirme sayfası dışındaki tüm sayfalardan oraya yönlendirir.
/// Program.cs içinde tüm controller'lara global olarak eklenir.
/// </summary>
public class MustChangePasswordFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true || !user.MustChangePassword())
            return;

        // Hesap işlemleri (şifre değiştirme, çıkış) serbest.
        var controller = context.RouteData.Values["controller"]?.ToString();
        if (controller == "Account")
            return;

        context.Result = new RedirectToActionResult("ChangePassword", "Account", new { area = "" });
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
