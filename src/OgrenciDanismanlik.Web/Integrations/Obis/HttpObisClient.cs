using System.Net;
using System.Net.Http.Json;

namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>
/// Bağımsız okul web servislerine HTTP üzerinden bağlanan istemci.
/// Harici servis kapalıysa veya ulaşılamazsa otomatik olarak dahili MockObisClient yedeğine düşer.
///  1) GET  api/advisors/{sicilNo}/students
///  2) GET  api/departments/{bolumKodu}/advisors
///  3) POST api/auth/verify  (true/false)
/// </summary>
public class HttpObisClient(
    HttpClient http,
    MockObisClient fallback,
    ILogger<HttpObisClient> logger) : IObisClient
{
    private static DateTime _fallbackUntilUtc = DateTime.MinValue;
    public Task<IReadOnlyList<ObisStudent>> GetStudentsByAdvisorAsync(string registryNumber, CancellationToken ct = default) =>
        TryHttpOrFallbackAsync(
            nameof(GetStudentsByAdvisorAsync),
            async token =>
            {
                var url = $"api/advisors/{Uri.EscapeDataString(registryNumber)}/students";
                var response = await http.GetAsync(url, token);
                if (response.StatusCode == HttpStatusCode.NotFound)
                    return (IReadOnlyList<ObisStudent>)[];

                response.EnsureSuccessStatusCode();
                var payload = await response.Content.ReadFromJsonAsync<AdvisorStudentsApiResponse>(token);
                if (payload?.Students is null)
                    return [];

                var list = new List<ObisStudent>(payload.Students.Count);
                foreach (var (studentNo, dto) in payload.Students)
                {
                    list.Add(new ObisStudent
                    {
                        StudentNumber = studentNo,
                        FullName = dto.FullName,
                        Faculty = dto.Faculty,
                        Department = dto.Department,
                        DepartmentCode = dto.DepartmentCode,
                        ClassYear = dto.ClassYear,
                        Gpa = dto.Gpa,
                        AcademicStatus = dto.AcademicStatus,
                        CanGraduate = dto.CanGraduate,
                        EducationType = dto.EducationType,
                        AdvisorRegistryNumber = payload.AdvisorRegistryNumber ?? registryNumber
                    });
                }
                return list;
            },
            token => fallback.GetStudentsByAdvisorAsync(registryNumber, token),
            ct);

    public Task<IReadOnlyList<ObisAdvisor>> GetAdvisorsByDepartmentAsync(string departmentCode, CancellationToken ct = default) =>
        TryHttpOrFallbackAsync(
            nameof(GetAdvisorsByDepartmentAsync),
            async token =>
            {
                var url = $"api/departments/{Uri.EscapeDataString(departmentCode)}/advisors";
                var response = await http.GetAsync(url, token);
                if (response.StatusCode == HttpStatusCode.NotFound)
                    return (IReadOnlyList<ObisAdvisor>)[];

                response.EnsureSuccessStatusCode();
                var payload = await response.Content.ReadFromJsonAsync<DepartmentAdvisorsApiResponse>(token);
                if (payload?.Advisors is null)
                    return [];

                var list = new List<ObisAdvisor>(payload.Advisors.Count);
                foreach (var (registryNo, dto) in payload.Advisors)
                {
                    list.Add(new ObisAdvisor
                    {
                        RegistryNumber = registryNo,
                        Title = dto.Title,
                        FullName = dto.FullName,
                        Email = dto.Email,
                        DepartmentCode = dto.DepartmentCode,
                        IsActive = dto.IsActive
                    });
                }
                return list;
            },
            token => fallback.GetAdvisorsByDepartmentAsync(departmentCode, token),
            ct);

    public Task<ObisStudent?> GetStudentAsync(string studentNumber, CancellationToken ct = default) =>
        TryHttpOrFallbackAsync(
            nameof(GetStudentAsync),
            async token =>
            {
                var response = await http.GetAsync($"api/students/{Uri.EscapeDataString(studentNumber)}", token);
                if (response.StatusCode == HttpStatusCode.NotFound)
                    return null;

                response.EnsureSuccessStatusCode();
                var payload = await response.Content.ReadFromJsonAsync<SingleStudentApiResponse>(token);
                if (payload?.Data is null)
                    return null;

                return new ObisStudent
                {
                    StudentNumber = payload.StudentNumber,
                    FullName = payload.Data.FullName,
                    Faculty = payload.Data.Faculty,
                    Department = payload.Data.Department,
                    DepartmentCode = payload.Data.DepartmentCode,
                    ClassYear = payload.Data.ClassYear,
                    Gpa = payload.Data.Gpa,
                    AcademicStatus = payload.Data.AcademicStatus,
                    CanGraduate = payload.Data.CanGraduate,
                    EducationType = payload.Data.EducationType,
                    AdvisorRegistryNumber = payload.AdvisorRegistryNumber
                };
            },
            token => fallback.GetStudentAsync(studentNumber, token),
            ct);

    public Task<ObisAuthResult> VerifyCredentialsAsync(string email, string password, CancellationToken ct = default) =>
        TryHttpOrFallbackAsync(
            nameof(VerifyCredentialsAsync),
            async token =>
            {
                var response = await http.PostAsJsonAsync("api/auth/verify", new { email, password }, token);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<ObisAuthResult>(token) ?? new ObisAuthResult { IsAuthenticated = false };
            },
            token => fallback.VerifyCredentialsAsync(email, password, token),
            ct);

    public Task<ObisAcademicCalendar?> GetAcademicCalendarAsync(CancellationToken ct = default) =>
        TryHttpOrFallbackAsync(
            nameof(GetAcademicCalendarAsync),
            async token =>
            {
                var response = await http.GetAsync("api/academic-calendar/current", token);
                if (!response.IsSuccessStatusCode)
                    return null;

                return await response.Content.ReadFromJsonAsync<ObisAcademicCalendar>(token);
            },
            token => fallback.GetAcademicCalendarAsync(token),
            ct);

    private async Task<T> TryHttpOrFallbackAsync<T>(
        string operation,
        Func<CancellationToken, Task<T>> httpCall,
        Func<CancellationToken, Task<T>> fallbackCall,
        CancellationToken ct)
    {
        if (DateTime.UtcNow < _fallbackUntilUtc)
            return await fallbackCall(ct);

        try
        {
            return await httpCall(ct);
        }
        catch (HttpRequestException ex)
        {
            _fallbackUntilUtc = DateTime.UtcNow.AddSeconds(60);
            logger.LogWarning(ex, "Harici OBİS/SSO servisine ({Operation}) ulaşılamadı; 60 sn boyunca dahili yedek istemci kullanılıyor.", operation);
            return await fallbackCall(ct);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            _fallbackUntilUtc = DateTime.UtcNow.AddSeconds(60);
            logger.LogWarning(ex, "Harici OBİS/SSO servisi ({Operation}) zaman aşımına uğradı; 60 sn boyunca dahili yedek istemci kullanılıyor.", operation);
            return await fallbackCall(ct);
        }
    }

    private sealed class AdvisorStudentsApiResponse
    {
        public string? AdvisorRegistryNumber { get; set; }
        public Dictionary<string, StudentItemDto>? Students { get; set; }
    }

    private sealed class SingleStudentApiResponse
    {
        public string StudentNumber { get; set; } = "";
        public string? AdvisorRegistryNumber { get; set; }
        public StudentItemDto? Data { get; set; }
    }

    private sealed class StudentItemDto
    {
        public string FullName { get; set; } = "";
        public string Faculty { get; set; } = "";
        public string Department { get; set; } = "";
        public string DepartmentCode { get; set; } = "";
        public int ClassYear { get; set; }
        public decimal? Gpa { get; set; }
        public string AcademicStatus { get; set; } = "Aktif";
        public bool CanGraduate { get; set; }
        public int EducationType { get; set; } = 1;
    }

    private sealed class DepartmentAdvisorsApiResponse
    {
        public string? DepartmentCode { get; set; }
        public Dictionary<string, AdvisorItemDto>? Advisors { get; set; }
    }

    private sealed class AdvisorItemDto
    {
        public string? Title { get; set; }
        public string FullName { get; set; } = "";
        public string? Email { get; set; }
        public string DepartmentCode { get; set; } = "";
        public bool IsActive { get; set; } = true;
    }
}
