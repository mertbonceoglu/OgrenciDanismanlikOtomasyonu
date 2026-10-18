namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>
/// OBİS ile konuşan servisin sözleşmesi. İki uygulaması vardır:
///  - MockObisClient : Geliştirme ortamı, JSON dosyasından sahte veri okur.
///  - HttpObisClient : Canlı ortam, gerçek OBİS API'sine HTTP isteği atar.
/// Hangisinin kullanılacağı appsettings.json > Obis:UseMock ile seçilir.
/// </summary>
public interface IObisClient
{
    /// <summary>Sicil numarası verilen danışmanın aktif öğrencilerini getirir.</summary>
    Task<IReadOnlyList<ObisStudent>> GetStudentsByAdvisorAsync(string registryNumber, CancellationToken ct = default);

    /// <summary>Tek bir öğrencinin güncel bilgisini getirir. Bulunamazsa null döner.</summary>
    Task<ObisStudent?> GetStudentAsync(string studentNumber, CancellationToken ct = default);
}
