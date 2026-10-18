using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Bilgi Formu - 1. Bölüm: Kişisel ve İletişim Bilgileri (öğrenci doldurur).</summary>
public class StudentPersonalInfo : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public string? PhotoPath { get; set; }
    public BloodType? BloodType { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? BirthPlace { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Nationality { get; set; }

    public HousingType? HousingType { get; set; }
    /// <summary>Barınma türü "Diğer" seçildiyse açıklaması.</summary>
    public string? HousingTypeOther { get; set; }
    public string? Address { get; set; }

    public string? PreviousSchool { get; set; }
}
