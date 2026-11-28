namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>appsettings.json içindeki "Obis" bölümü.</summary>
public class ObisOptions
{
    public const string SectionName = "Obis";

    /// <summary>
    /// false: Bağımsız OBİS Web Servis API'sine (BaseUrl) HTTP isteği atar (varsayılan).
    /// true: Yalnızca acil çevrimdışı test yedeği için yerel JSON kullanır.
    /// </summary>
    public bool UseMock { get; set; } = false;

    public string BaseUrl { get; set; } = "http://localhost:5174";
    public string? ApiKey { get; set; }
    public string[] DepartmentCodes { get; set; } = ["331100"];

    /// <summary>Otomatik senkronizasyonun kaç dakikada bir çalışacağı. 0 ise otomatik çalışmaz.</summary>
    public int SyncIntervalMinutes { get; set; } = 360;
}
