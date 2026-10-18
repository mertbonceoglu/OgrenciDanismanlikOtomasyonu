namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>
/// OBİS'ten gelen öğrenci verisi. Gerçek API'nin alan adları farklıysa
/// sadece HttpObisClient içindeki dönüşüm (veya [JsonPropertyName]) güncellenir;
/// sistemin geri kalanı bu sınıfı kullanmaya devam eder.
/// </summary>
public class ObisStudent
{
    public string StudentNumber { get; set; } = null!;
    public string NationalId { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;

    /// <summary>Bölüm kodu. Units tablosundaki Code alanı ile eşleştirilir.</summary>
    public string DepartmentCode { get; set; } = null!;

    /// <summary>1: Normal Öğretim, 2: İkinci Öğretim</summary>
    public int EducationType { get; set; } = 1;

    public int ClassYear { get; set; } = 1;
    public decimal? Gpa { get; set; }

    /// <summary>"Aktif", "Pasif" veya "Mezun".</summary>
    public string Status { get; set; } = "Aktif";

    /// <summary>Öğrencinin OBİS'teki danışmanının sicil numarası.</summary>
    public string? AdvisorRegistryNumber { get; set; }

    public bool IsActive => string.Equals(Status, "Aktif", StringComparison.OrdinalIgnoreCase);
}
