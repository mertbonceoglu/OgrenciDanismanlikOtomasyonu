using System.Security.Claims;

namespace OgrenciDanismanlik.Web.Infrastructure;

/// <summary>Giriş yapmış kullanıcıya ait cookie içinde tutulan özel bilgilerin (claim) adları.</summary>
public static class AppClaimTypes
{
    public const string AdvisorId = "advisor_id";
    public const string StudentId = "student_id";
    public const string MustChangePassword = "must_change_password";
}

/// <summary>Controller ve View'larda giriş yapan kullanıcının bilgilerine kolay erişim.</summary>
public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Kullanıcı danışman değilse null döner.</summary>
    public static int? GetAdvisorId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(AppClaimTypes.AdvisorId), out var id) ? id : null;

    /// <summary>Kullanıcı öğrenci değilse null döner.</summary>
    public static int? GetStudentId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(AppClaimTypes.StudentId), out var id) ? id : null;

    public static bool MustChangePassword(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimTypes.MustChangePassword) == "true";
}
