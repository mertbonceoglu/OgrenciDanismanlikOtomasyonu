using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Bilgi Formu - 2. Bölüm: Sağlık ve Özel Durumlar (öğrenci doldurur).</summary>
public class StudentHealthInfo : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    // Resmi sağlık kurulu raporu olan engel
    public bool HasDisability { get; set; }
    public int? DisabilityPercentage { get; set; }
    public string? DisabilityDescription { get; set; }

    // Resmi raporu olmayan (gayri resmi) sağlık veya ders içi özel problem
    public bool HasNonReportedIssue { get; set; }
    public string? NonReportedIssueDescription { get; set; }

    public bool HasChronicIllness { get; set; }
    public string? ChronicIllnessDescription { get; set; }

    /// <summary>Şehit veya gazi çocuğu mu?</summary>
    public bool IsMartyrOrVeteranChild { get; set; }

    /// <summary>Yetiştirme yurdunda kaldı mı?</summary>
    public bool StayedInOrphanage { get; set; }

    /// <summary>Doğal afet (deprem, sel, yangın) mağduru mu?</summary>
    public bool IsDisasterVictim { get; set; }

    /// <summary>Milli sporcu mu?</summary>
    public bool IsNationalAthlete { get; set; }
}
