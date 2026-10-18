using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Bilgi Formu - 2. Bölüm: Sağlık ve Özel Durumlar (öğrenci doldurur).</summary>
public class StudentHealthInfo : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public bool HasDisability { get; set; }
    public int? DisabilityPercentage { get; set; }
    public string? DisabilityDescription { get; set; }

    public bool HasChronicIllness { get; set; }
    public string? ChronicIllnessDescription { get; set; }

    /// <summary>Şehit veya gazi çocuğu mu?</summary>
    public bool IsMartyrOrVeteranChild { get; set; }

    /// <summary>Yetiştirme yurdunda kaldı mı?</summary>
    public bool StayedInOrphanage { get; set; }
}
