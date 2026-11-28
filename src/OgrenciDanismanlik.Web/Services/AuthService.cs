using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Integrations.Obis;

namespace OgrenciDanismanlik.Web.Services;

/// <summary>
/// Giriş / çıkış işlemleri.
/// Şifreler veritabanında TUTULMAZ; kimlik doğrulama 3. Web Servisi (true/false) ile yapılır.
/// </summary>
public class AuthService(
    AppDbContext db,
    IObisClient obis,
    ObisSyncService syncService,
    IHttpContextAccessor httpContextAccessor)
{
    private HttpContext HttpContext => httpContextAccessor.HttpContext!;

    /// <summary>
    /// Kurumsal e-posta ve şifreyi okulun kimlik doğrulama (SSO) web servisine sorar.
    /// Doğrulama true ise yerel veritabanındaki Users tablosundan profili ve rolü (Admin/Advisor/Student) okur.
    /// </summary>
    public async Task<User?> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var auth = await obis.VerifyCredentialsAsync(normalizedEmail, password, ct);
        if (!auth.IsAuthenticated)
            return null;

        var user = await LoadUserAsync(normalizedEmail, ct);
        if (user is not null)
            return user;

        // Kullanıcı SSO tarafından doğrulandı ancak yerel veritabanına henüz senkronize edilmemişse çek.
        if (normalizedEmail.EndsWith("@ogr.selcuk.edu.tr", StringComparison.OrdinalIgnoreCase))
        {
            var studentNo = normalizedEmail.Split('@')[0];
            var synced = await syncService.SyncSingleStudentAsync(studentNo, ct);
            if (synced)
                user = await LoadUserAsync(normalizedEmail, ct);
        }
        else if (normalizedEmail.EndsWith("@selcuk.edu.tr", StringComparison.OrdinalIgnoreCase))
        {
            await syncService.SyncAllAsync($"Giriş ({normalizedEmail})", ct);
            user = await LoadUserAsync(normalizedEmail, ct);
        }

        return user;
    }

    private Task<User?> LoadUserAsync(string normalizedEmail, CancellationToken ct) =>
        db.Users
            .Include(u => u.Advisor).ThenInclude(a => a!.Department).ThenInclude(d => d.Parent)
            .Include(u => u.Student).ThenInclude(s => s!.Department).ThenInclude(d => d.Parent)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail || u.UserName == normalizedEmail, ct);

    /// <summary>Kullanıcı için oturum cookie'si oluşturur.</summary>
    public async Task SignInAsync(User user)
    {
        var facultyName = user.Student?.Department?.Parent?.Name
            ?? user.Advisor?.Department?.Parent?.Name;

        if (string.IsNullOrWhiteSpace(facultyName))
        {
            var faculties = await db.Units
                .Where(u => u.Type == UnitType.Faculty && u.IsActive)
                .Select(u => u.Name)
                .ToListAsync();
            facultyName = faculties.Count == 1 ? faculties[0] : "Teknoloji Fakültesi";
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email ?? user.UserName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(AppClaimTypes.FacultyName, facultyName)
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

    public static (string Action, string Controller, string Area) GetHomeRoute(string? role) => role switch
    {
        nameof(UserRole.Admin) => ("Index", "Home", "Admin"),
        nameof(UserRole.Advisor) => ("Index", "Home", "Advisor"),
        nameof(UserRole.Student) => ("Index", "Home", "Student"),
        _ => ("Login", "Account", "")
    };
}
