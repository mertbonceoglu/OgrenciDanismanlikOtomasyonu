using System.Net;
using System.Net.Http.Json;

namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>
/// Gerçek OBİS API'sine bağlanan istemci.
///
/// ÖNEMLİ: Gerçek API'nin dokümanı henüz elimizde olmadığı için adresler varsayımdır:
///   GET {BaseUrl}/advisors/{sicilNo}/students   -> ObisStudent listesi
///   GET {BaseUrl}/students/{ogrenciNo}          -> ObisStudent (yoksa 404)
/// Gerçek API farklıysa SADECE bu dosyadaki adresler / alan eşleştirmeleri güncellenmelidir.
/// </summary>
public class HttpObisClient(HttpClient http) : IObisClient
{
    public async Task<IReadOnlyList<ObisStudent>> GetStudentsByAdvisorAsync(string registryNumber, CancellationToken ct = default)
    {
        var url = $"advisors/{Uri.EscapeDataString(registryNumber)}/students";
        return await http.GetFromJsonAsync<List<ObisStudent>>(url, ct) ?? [];
    }

    public async Task<ObisStudent?> GetStudentAsync(string studentNumber, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"students/{Uri.EscapeDataString(studentNumber)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ObisStudent>(ct);
    }
}
