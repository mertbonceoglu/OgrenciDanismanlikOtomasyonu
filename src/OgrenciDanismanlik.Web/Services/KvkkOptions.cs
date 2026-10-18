namespace OgrenciDanismanlik.Web.Services;

/// <summary>appsettings.json içindeki "Kvkk" bölümü.</summary>
public class KvkkOptions
{
    public const string SectionName = "Kvkk";

    /// <summary>
    /// KVKK metninin sürümü. Metin (Views/Student/Kvkk/_KvkkText.cshtml) değiştirildiğinde
    /// bu değer artırılırsa tüm öğrencilerden yeniden onay istenir.
    /// </summary>
    public string Version { get; set; } = "1.0";
}
