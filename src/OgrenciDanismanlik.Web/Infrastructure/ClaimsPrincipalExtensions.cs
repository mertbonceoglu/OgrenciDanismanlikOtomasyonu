using System.Security.Claims;

namespace OgrenciDanismanlik.Web.Infrastructure;

public static class AppClaimTypes
{
    public const string AdvisorId = "advisor_id";
    public const string StudentId = "student_id";
    public const string FacultyName = "faculty_name";
}

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static int? GetAdvisorId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(AppClaimTypes.AdvisorId), out var id) ? id : null;

    public static int? GetStudentId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(AppClaimTypes.StudentId), out var id) ? id : null;

    public static string? GetFacultyName(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimTypes.FacultyName);
}
