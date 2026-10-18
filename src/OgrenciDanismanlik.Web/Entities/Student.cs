using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Öğrenci. Bu tablodaki alanlar OBİS'ten gelir ve öğrenci tarafından DEĞİŞTİRİLEMEZ.
/// Öğrencinin kendi doldurduğu bilgi formu alanları ayrı tablolardadır
/// (PersonalInfo, HealthInfo, Parents, FamilyInfo).
/// </summary>
public class Student : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    // ---- OBİS'ten gelen bilgiler ----
    public string StudentNumber { get; set; } = null!;
    public string NationalId { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public int DepartmentId { get; set; }
    public Unit Department { get; set; } = null!;
    public EducationType EducationType { get; set; }
    public int ClassYear { get; set; }
    public decimal? Gpa { get; set; }
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    public DateTime? LastSyncedAt { get; set; }

    /// <summary>Şu anki danışman. Geçmiş danışmanlar AdvisorAssignments tablosundadır.</summary>
    public int? CurrentAdvisorId { get; set; }
    public Advisor? CurrentAdvisor { get; set; }

    // ---- Form / KVKK durumu ----
    /// <summary>KVKK metninin onaylandığı tarih. null ise öğrenci henüz onaylamamıştır.</summary>
    public DateTime? KvkkApprovedAt { get; set; }

    /// <summary>Onaylanan KVKK metninin sürümü. Metin değişirse öğrenciden yeniden onay istenir.</summary>
    public string? KvkkVersion { get; set; }

    /// <summary>Bilgi formunun eksiksiz doldurulup "doğruluğunu beyan ederim" ile tamamlandığı tarih.</summary>
    public DateTime? FormCompletedAt { get; set; }

    // ---- Bilgi formu bölümleri ----
    public StudentPersonalInfo? PersonalInfo { get; set; }
    public StudentHealthInfo? HealthInfo { get; set; }
    public StudentFamilyInfo? FamilyInfo { get; set; }
    public ICollection<StudentParent> Parents { get; set; } = new List<StudentParent>();

    public ICollection<AdvisorAssignment> AdvisorAssignments { get; set; } = new List<AdvisorAssignment>();
    public ICollection<AdvisorNote> Notes { get; set; } = new List<AdvisorNote>();

    public string FullName => $"{FirstName} {LastName}";
}
