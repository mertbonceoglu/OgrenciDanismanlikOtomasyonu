using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Models;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Controllers;

/// <summary>Giriş, çıkış ve şifre değiştirme sayfaları.</summary>
public class AccountController(AuthService authService) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToHome();

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await authService.ValidateCredentialsAsync(model.UserName, model.Password);
        if (user is null)
        {
            ModelState.AddModelError("", "Kullanıcı adı veya şifre hatalı.");
            return View(model);
        }
        if (!user.IsActive)
        {
            ModelState.AddModelError("", "Hesabınız pasif durumdadır. Lütfen bölüm sekreterliği ile iletişime geçin.");
            return View(model);
        }

        await authService.SignInAsync(user);

        if (user.MustChangePassword)
            return RedirectToAction(nameof(ChangePassword));

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        var (action, controller, area) = AuthService.GetHomeRoute(user.Role.ToString());
        return RedirectToAction(action, controller, new { area });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await authService.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var success = await authService.ChangePasswordAsync(User.GetUserId(), model.CurrentPassword, model.NewPassword);
        if (!success)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Mevcut şifre hatalı.");
            return View(model);
        }

        TempData["Success"] = "Şifreniz başarıyla değiştirildi.";
        return RedirectToHome();
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectToHome()
    {
        var (action, controller, area) = AuthService.GetHomeRoute(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value);
        return RedirectToAction(action, controller, new { area });
    }
}
