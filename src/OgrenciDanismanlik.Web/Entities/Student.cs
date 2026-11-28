using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Öğrenci. Resmi bilgiler bağımsız OBİS web servisinden çekilir ve değiştirilemez.
/// Öğrencinin doldurduğu bilgi formu alanları ayrı tablolardadır.
/// </summary>
public class Student : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    // ---- OBİS Web Servisinden gelen bilgiler ----
    public string StudentNumber { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public int DepartmentId { get; set; }
    public Unit Department { get; set; } = null!;
    public EducationType EducationType { get; set; }
    public int ClassYear { get; set; }
    public decimal? Gpa { get; set; }
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    public bool CanGraduate { get; set; }
    public DateTime? LastSyncedAt { get; set; }

    /// <summary>Şu anki danışman. Geçmiş danışmanlar AdvisorAssignments tablosundadır.</summary>
    public int? CurrentAdvisorId { get; set; }
    public Advisor? CurrentAdvisor { get; set; }

    // ---- Form / KVKK durumu ----
    public DateTime? KvkkApprovedAt { get; set; }
    public string? KvkkVersion { get; set; }
    public DateTime? FormCompletedAt { get; set; }

    // ---- Bilgi formu bölümleri ----
    public StudentPersonalInfo? PersonalInfo { get; set; }
    public StudentHealthInfo? HealthInfo { get; set; }
    public StudentFamilyInfo? FamilyInfo { get; set; }
    public ICollection<StudentParent> Parents { get; set; } = new List<StudentParent>();
    public ICollection<StudentScholarship> OtherScholarships { get; set; } = new List<StudentScholarship>();

    public ICollection<AdvisorAssignment> AdvisorAssignments { get; set; } = new List<AdvisorAssignment>();
    public ICollection<AdvisorNote> Notes { get; set; } = new List<AdvisorNote>();

    public string FullName => $"{FirstName} {LastName}";
}
