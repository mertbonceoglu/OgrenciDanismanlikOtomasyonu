using System.Text.Json;
using Microsoft.Extensions.Options;

namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>
/// Geliştirme ortamı için sahte OBİS servisi. Verileri MockData/obis-mock-data.json
/// dosyasından okur. Dosya her istekte yeniden okunduğu için uygulama çalışırken
/// JSON'da bir öğrencinin danışmanını veya durumunu değiştirip "Şimdi Senkronize Et"
/// diyerek senkronizasyonu test edebilirsiniz.
/// </summary>
public class MockObisClient(IOptions<ObisOptions> options, IWebHostEnvironment env) : IObisClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<IReadOnlyList<ObisStudent>> GetStudentsByAdvisorAsync(string registryNumber, CancellationToken ct = default)
    {
        var students = await ReadAllAsync(ct);
        return students
            .Where(s => s.AdvisorRegistryNumber == registryNumber && s.IsActive)
            .ToList();
    }

    public async Task<ObisStudent?> GetStudentAsync(string studentNumber, CancellationToken ct = default)
    {
        var students = await ReadAllAsync(ct);
        return students.FirstOrDefault(s => s.StudentNumber == studentNumber);
    }

    private async Task<List<ObisStudent>> ReadAllAsync(CancellationToken ct)
    {
        var path = Path.Combine(env.ContentRootPath, options.Value.MockDataPath);
        if (!File.Exists(path))
            return [];

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<ObisStudent>>(stream, JsonOptions, ct) ?? [];
    }
}
