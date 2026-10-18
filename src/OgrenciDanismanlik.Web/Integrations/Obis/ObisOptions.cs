namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>appsettings.json içindeki "Obis" bölümü.</summary>
public class ObisOptions
{
    public const string SectionName = "Obis";

    /// <summary>
    /// true: Sahte (mock) veri kullanılır (MockData/obis-mock-data.json).
    /// false: Gerçek OBİS API'sine (BaseUrl) bağlanılır.
    /// Canlıya geçerken sadece bu değeri false yapıp BaseUrl/ApiKey girmek yeterlidir.
    /// </summary>
    public bool UseMock { get; set; } = true;

    public string? BaseUrl { get; set; }
    public string? ApiKey { get; set; }

    /// <summary>Mock veri dosyasının yolu (uygulama klasörüne göre).</summary>
    public string MockDataPath { get; set; } = "MockData/obis-mock-data.json";

    /// <summary>Otomatik senkronizasyonun kaç dakikada bir çalışacağı. 0 ise otomatik çalışmaz.</summary>
    public int SyncIntervalMinutes { get; set; } = 360;
}
