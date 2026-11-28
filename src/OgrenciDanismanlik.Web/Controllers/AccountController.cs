using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Models;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Controllers;

/// <summary>Giriş ve çıkış işlemleri. Şifre doğrulama bağımsız web servisinden yapılır; kayıt veya şifre değiştirme yoktur.</summary>
public class AccountController(AuthService authService, ILogger<AccountController> logger) : Controller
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

        User? user;
        try
        {
            user = await authService.ValidateCredentialsAsync(model.Email, model.Password);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Okul kimlik doğrulama web servisine ulaşılamadı.");
            ModelState.AddModelError("", "Okul kimlik doğrulama web servisine bağlanılamadı. Lütfen servisin çalıştığından emin olun.");
            return View(model);
        }

        if (user is null)
        {
            ModelState.AddModelError("", "Kurumsal e-posta adresi veya şifre hatalı.");
            return View(model);
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError("", "Hesabınız pasif durumdadır. Lütfen öğrenci işleri ile iletişime geçin.");
            return View(model);
        }

        await authService.SignInAsync(user);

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

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectToHome()
    {
        var (action, controller, area) = AuthService.GetHomeRoute(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value);
        return RedirectToAction(action, controller, new { area });
    }
}
