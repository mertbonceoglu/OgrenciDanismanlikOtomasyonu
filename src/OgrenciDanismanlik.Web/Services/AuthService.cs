using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;

namespace OgrenciDanismanlik.Web.Services;

/// <summary>
/// Giriş / çıkış / şifre değiştirme işlemleri.
/// Şifreler ASP.NET Core'un PasswordHasher sınıfı ile (PBKDF2) hash'lenerek saklanır.
/// İleride SSO bağlanırsa değişecek yer bu sınıftır.
/// </summary>
public class AuthService(AppDbContext db, IPasswordHasher<User> passwordHasher, IHttpContextAccessor httpContextAccessor)
{
    private HttpContext HttpContext => httpContextAccessor.HttpContext!;

    /// <summary>Kullanıcı adı ve şifre doğruysa kullanıcıyı döner, değilse null.</summary>
    public async Task<User?> ValidateCredentialsAsync(string userName, string password)
    {
        var user = await db.Users
            .Include(u => u.Advisor)
            .Include(u => u.Student)
            .FirstOrDefaultAsync(u => u.UserName == userName.Trim());

        if (user is null)
            return null;

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    /// <summary>Kullanıcı için oturum cookie'si oluşturur.</summary>
    public async Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(AppClaimTypes.MustChangePassword, user.MustChangePassword ? "true" : "false")
        };

        if (user.Advisor is not null)
            claims.Add(new Claim(AppClaimTypes.AdvisorId, user.Advisor.Id.ToString()));
        if (user.Student is not null)
            claims.Add(new Claim(AppClaimTypes.StudentId, user.Student.Id.ToString()));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        user.LastLoginAt = DateTime.Now;
        await db.SaveChangesAsync();
    }

    public Task SignOutAsync() =>
        HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    /// <summary>Mevcut şifre doğruysa şifreyi değiştirir ve oturumu yeniler.</summary>
    public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        var user = await db.Users
            .Include(u => u.Advisor)
            .Include(u => u.Student)
            .FirstAsync(u => u.Id == userId);

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
            return false;

        user.PasswordHash = passwordHasher.HashPassword(user, newPassword);
        user.MustChangePassword = false;
        await db.SaveChangesAsync();

        // Cookie içindeki "şifre değiştirmeli" bilgisini güncellemek için yeniden giriş yaptır.
        await SignInAsync(user);
        return true;
    }

    /// <summary>Kullanıcının rolüne göre ana sayfasını belirler.</summary>
    public static (string Action, string Controller, string Area) GetHomeRoute(string? role) => role switch
    {
        nameof(UserRole.Admin) => ("Index", "Home", "Admin"),
        nameof(UserRole.Advisor) => ("Index", "Home", "Advisor"),
        nameof(UserRole.Student) => ("Index", "Home", "Student"),
        _ => ("Login", "Account", "")
    };
}
