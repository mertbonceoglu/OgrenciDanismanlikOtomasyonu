using System.ComponentModel.DataAnnotations;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Student.Models;

public class StudentFormViewModel
{
    public string StudentNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public int ClassYear { get; set; }
    public EducationType EducationType { get; set; }
    public decimal? Gpa { get; set; }
    public bool CanGraduate { get; set; }
    public DateTime? FormCompletedAt { get; set; }

    // 1. Kişisel & İletişim + Webcam
    public string? ExistingPhotoPath { get; set; }
    public IFormFile? PhotoFile { get; set; }
    public string? WebcamPhotoBase64 { get; set; }

    [Display(Name = "Kan Grubu")]
    public BloodType? BloodType { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Cep Telefonu")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta Adresi")]
    public string? Email { get; set; }

    [Display(Name = "Doğum Yeri")]
    public string? BirthPlace { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Display(Name = "Barınma Türü")]
    public HousingType? HousingType { get; set; }

    [Display(Name = "Barınma Türü (Diğer Açıklaması)")]
    public string? HousingTypeOther { get; set; }

    [Display(Name = "İkamet / Kaldığı Adres")]
    public string? Address { get; set; }

    [Display(Name = "Önceki Mezun Olduğu Okul")]
    public string? PreviousSchool { get; set; }

    // 2. Sağlık & Özel Durum
    public bool HasDisability { get; set; }

    [Range(0, 100, ErrorMessage = "Engel yüzdesi 0 ile 100 arasında olmalıdır.")]
    public int? DisabilityPercentage { get; set; }
    public string? DisabilityDescription { get; set; }

    public bool HasNonReportedIssue { get; set; }
    public string? NonReportedIssueDescription { get; set; }

    public bool HasChronicIllness { get; set; }
    public string? ChronicIllnessDescription { get; set; }

    public bool IsMartyrOrVeteranChild { get; set; }
    public bool StayedInOrphanage { get; set; }
    public bool IsDisasterVictim { get; set; }
    public bool IsNationalAthlete { get; set; }

    // 3. Anne & Baba
    public ParentFormSection Mother { get; set; } = new();
    public ParentFormSection Father { get; set; } = new();

    // 4. Aile, Kardeşler & Ekonomi
    public ParentsMaritalStatus? ParentsMaritalStatus { get; set; }
    public string? FamilyCity { get; set; }
    public string? FamilyAddress { get; set; }
    public string? FamilyPhone { get; set; }

    public DisabledFamilyMembers DisabledFamilyMembers { get; set; } = DisabledFamilyMembers.None;
    public int[] SelectedDisabledFamilyMembers { get; set; } = [];
    public string? DisabledSiblingNote { get; set; }

    public decimal? FamilyMonthlyIncome { get; set; }
    public FamilyHousingType? FamilyHousingType { get; set; }
    public FamilyAssets FamilyAssets { get; set; } = FamilyAssets.None;
    public int[] SelectedFamilyAssets { get; set; } = [];

    public int SiblingsInPrimaryOrMiddleSchool { get; set; }
    public int SiblingsInHighSchool { get; set; }
    public int SiblingsInUniversityInCity { get; set; }
    public int SiblingsInUniversityOutOfCity { get; set; }
    public int TotalSiblings { get; set; }

    // KYK Burs ve Kredi (aynı anda seçilemez) + Diğer Kurum Bursu (yalnızca tutar)
    public bool ReceivesKykScholarship { get; set; }
    public decimal? KykScholarshipAmount { get; set; }

    public bool HasStudentLoan { get; set; }
    public decimal? StudentLoanAmount { get; set; }

    public bool ReceivesOtherScholarship { get; set; }
    public decimal? OtherScholarshipAmount { get; set; }

    public StudentWorkType WorkType { get; set; } = StudentWorkType.None;
    public decimal? WorkIncome { get; set; }

    public bool DeclareAccuracy { get; set; }
}

public class ParentFormSection
{
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public ParentEmploymentStatus? EmploymentStatus { get; set; }
    public string? Occupation { get; set; }
    public bool? HasSocialSecurity { get; set; }
    public string? Workplace { get; set; }
    public decimal? MonthlyIncome { get; set; }
    public EducationLevel? EducationLevel { get; set; }
    public bool IsAlive { get; set; } = true;
    public int? DeathYear { get; set; }
}
