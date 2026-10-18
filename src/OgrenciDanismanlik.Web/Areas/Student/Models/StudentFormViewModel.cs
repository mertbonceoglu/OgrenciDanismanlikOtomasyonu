using System.ComponentModel.DataAnnotations;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Student.Models;

public class StudentFormViewModel
{
    // Read-only info from OBIS
    public string StudentNumber { get; set; } = "";
    public string NationalId { get; set; } = "";
    public string FullName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public EducationType EducationType { get; set; }
    public decimal? Gpa { get; set; }
    public DateTime? FormCompletedAt { get; set; }

    // Section 1: Personal & Contact
    public string? ExistingPhotoPath { get; set; }
    public IFormFile? PhotoFile { get; set; }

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

    [Display(Name = "Uyruğu")]
    public string? Nationality { get; set; }

    [Display(Name = "Barınma Türü")]
    public HousingType? HousingType { get; set; }

    [Display(Name = "Barınma Türü (Diğer Açıklaması)")]
    public string? HousingTypeOther { get; set; }

    [Display(Name = "İkamet / Kaldığı Adres")]
    public string? Address { get; set; }

    [Display(Name = "Önceki Mezun Olduğu Okul")]
    public string? PreviousSchool { get; set; }

    // Section 2: Health & Special Status
    [Display(Name = "Engel Durumu")]
    public bool HasDisability { get; set; }

    [Range(0, 100, ErrorMessage = "Engel yüzdesi 0 ile 100 arasında olmalıdır.")]
    [Display(Name = "Engel Yüzdesi (%)")]
    public int? DisabilityPercentage { get; set; }

    [Display(Name = "Engel Açıklaması")]
    public string? DisabilityDescription { get; set; }

    [Display(Name = "Kronik Hastalık")]
    public bool HasChronicIllness { get; set; }

    [Display(Name = "Kronik Hastalık Açıklaması")]
    public string? ChronicIllnessDescription { get; set; }

    [Display(Name = "Şehit veya Gazi Çocuğu musunuz?")]
    public bool IsMartyrOrVeteranChild { get; set; }

    [Display(Name = "Yetiştirme Yurdunda Kaldınız mı?")]
    public bool StayedInOrphanage { get; set; }

    // Section 3: Mother & Father
    public ParentFormSection Mother { get; set; } = new();
    public ParentFormSection Father { get; set; } = new();

    // Section 4: Family, Siblings & Economy
    [Display(Name = "Anne-Baba Birliktelik Durumu")]
    public ParentsMaritalStatus? ParentsMaritalStatus { get; set; }

    [Display(Name = "Ailenin Halen Oturmakta Olduğu Adres")]
    public string? FamilyAddress { get; set; }

    [Display(Name = "Aile Telefon Numarası")]
    public string? FamilyPhone { get; set; }

    [Display(Name = "Ailede Engelli Birey")]
    public DisabledFamilyMembers DisabledFamilyMembers { get; set; } = DisabledFamilyMembers.None;

    [Display(Name = "Engelli Kardeş Varsa Açıklama")]
    public string? DisabledSiblingNote { get; set; }

    [Display(Name = "Ailenin Ortalama Aylık Geliri (TL)")]
    public decimal? FamilyMonthlyIncome { get; set; }

    [Display(Name = "Ailenin Oturduğu Ev")]
    public FamilyHousingType? FamilyHousingType { get; set; }

    [Display(Name = "Ailenin Sahip Olduğu Mülkler")]
    public FamilyAssets FamilyAssets { get; set; } = FamilyAssets.None;

    [Display(Name = "Okul Öncesi, İlköğretim ve Ortaokulda Okuyan Kardeş Sayısı")]
    public int SiblingsInPrimaryOrMiddleSchool { get; set; }

    [Display(Name = "Lise ve Açık Öğretimde Okuyan Kardeş Sayısı")]
    public int SiblingsInHighSchool { get; set; }

    [Display(Name = "Üniversite (Kent İçi) Okuyan Kardeş Sayısı")]
    public int SiblingsInUniversityInCity { get; set; }

    [Display(Name = "Üniversite (Kent Dışı) Okuyan Kardeş Sayısı")]
    public int SiblingsInUniversityOutOfCity { get; set; }

    [Display(Name = "Toplam Kardeş Sayısı")]
    public int TotalSiblings { get; set; }

    // Student's own economics
    [Display(Name = "Burs Alıyor musunuz?")]
    public bool HasScholarship { get; set; }

    [Display(Name = "Burs Miktarı (TL)")]
    public decimal? ScholarshipAmount { get; set; }

    [Display(Name = "Öğrenim Kredisi Alıyor musunuz?")]
    public bool HasStudentLoan { get; set; }

    [Display(Name = "Öğrenim Kredisi Miktarı (TL)")]
    public decimal? StudentLoanAmount { get; set; }

    [Display(Name = "Çalışıyor musunuz?")]
    public bool IsWorking { get; set; }

    [Display(Name = "Çalışma Geliri (TL)")]
    public decimal? WorkIncome { get; set; }

    // Submission declaration
    public bool DeclareAccuracy { get; set; }
}

public class ParentFormSection
{
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Occupation { get; set; }
    public bool? HasSocialSecurity { get; set; }
    public string? Workplace { get; set; }
    public decimal? MonthlyIncome { get; set; }
    public EducationLevel? EducationLevel { get; set; }
    public bool IsAlive { get; set; } = true;
    public int? DeathYear { get; set; }
}
