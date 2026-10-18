using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OgrenciDanismanlik.Web.Models;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Controllers;

public class HomeController : Controller
{
    /// <summary>Ana adres: kullanıcıyı rolüne göre kendi paneline yönlendirir.</summary>
    [Authorize]
    public IActionResult Index()
    {
        var (action, controller, area) = AuthService.GetHomeRoute(User.FindFirstValue(ClaimTypes.Role));
        return RedirectToAction(action, controller, new { area });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
