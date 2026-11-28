using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Bilgi Formu - 4. Bölüm: Aile ve Ekonomik Durum (öğrenci doldurur).</summary>
public class StudentFamilyInfo : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    // ---- Aile ----
    public ParentsMaritalStatus? ParentsMaritalStatus { get; set; }
    public string? FamilyCity { get; set; }
    public string? FamilyAddress { get; set; }
    public string? FamilyPhone { get; set; }

    public DisabledFamilyMembers DisabledFamilyMembers { get; set; } = DisabledFamilyMembers.None;
    public string? DisabledSiblingNote { get; set; }

    public decimal? FamilyMonthlyIncome { get; set; }
    public FamilyHousingType? FamilyHousingType { get; set; }
    public FamilyAssets FamilyAssets { get; set; } = FamilyAssets.None;

    // ---- Kardeşler ----
    public int SiblingsInPrimaryOrMiddleSchool { get; set; }
    public int SiblingsInHighSchool { get; set; }
    public int SiblingsInUniversityInCity { get; set; }
    public int SiblingsInUniversityOutOfCity { get; set; }
    /// <summary>Okumayanlar dahil toplam kardeş sayısı.</summary>
    public int TotalSiblings { get; set; }

    // ---- Öğrencinin kendi ekonomik durumu ----
    public bool ReceivesKykScholarship { get; set; }
    public decimal? KykScholarshipAmount { get; set; }

    public bool ReceivesOtherScholarship { get; set; }
    public decimal? OtherScholarshipAmount { get; set; }

    /// <summary>KYK veya diğer kurumlardan toplam karşılıksız burs durumu.</summary>
    public bool HasScholarship { get; set; }
    public decimal? ScholarshipAmount { get; set; }

    public bool HasStudentLoan { get; set; }
    public decimal? StudentLoanAmount { get; set; }

    public StudentWorkType WorkType { get; set; } = StudentWorkType.None;
    public bool IsWorking { get; set; }
    public decimal? WorkIncome { get; set; }
}
