using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Akademik dönem, yıllık net asgari ücret ve değiştirilebilir 100 puanlık burs değerlendirme kriterleri.
/// </summary>
public class SystemSetting : BaseEntity
{
    // ---- Öğretim Yılı ve Dönem Bilgisi ----
    public string AcademicYear { get; set; } = "2026-2027";
    public string SemesterName { get; set; } = "Güz Dönemi";
    public DateOnly SemesterStartDate { get; set; } = new(2026, 9, 21);
    public DateOnly SemesterEndDate { get; set; } = new(2027, 1, 8);
    public string ActiveDepartmentCode { get; set; } = "331100";

    // ---- Yıllık Net Asgari Ücret ----
    public decimal NetMinimumWage { get; set; } = 22104m;

    // ---- A. Ekonomik Durum ve Kişi Başı Gelir (Net Asgari Ücret % dilimleri) ----
    public int IncomeRatio1Percent { get; set; } = 25;
    public int IncomeRatio1Points { get; set; } = 40;

    public int IncomeRatio2Percent { get; set; } = 40;
    public int IncomeRatio2Points { get; set; } = 30;

    public int IncomeRatio3Percent { get; set; } = 60;
    public int IncomeRatio3Points { get; set; } = 20;

    public int IncomeRatio4Percent { get; set; } = 80;
    public int IncomeRatio4Points { get; set; } = 10;

    public int IncomeAboveRatio4Points { get; set; } = 0;

    // ---- B. Aile ve Sosyal Durum ----
    public int MaxFamilyPoints { get; set; } = 20;
    public int BothParentsDeceasedOrOrphanagePoints { get; set; } = 20;
    public int OneParentDeceasedPoints { get; set; } = 12;
    public int ParentsDivorcedPoints { get; set; } = 8;
    public int DisabledFamilyMemberPoints { get; set; } = 8;

    // ---- C. Barınma ve İkamet Durumu ----
    public int MaxHousingPoints { get; set; } = 15;
    public int FamilyRentPoints { get; set; } = 6;
    public int FamilyMortgagePoints { get; set; } = 3;
    public int StudentPrivateDormOrRentPoints { get; set; } = 9;
    public int StudentKykDormPoints { get; set; } = 5;
    public int StudentWithFamilyPoints { get; set; } = 0;

    // ---- D. Okuyan Kardeş Sayısı ----
    public int MaxSiblingPoints { get; set; } = 10;
    public int UnivSiblingPoints { get; set; } = 4;
    public int MaxUnivSiblingPoints { get; set; } = 8;
    public int K12SiblingPoints { get; set; } = 2;
    public int MaxK12SiblingPoints { get; set; } = 6;

    // ---- E. Öğrencinin Gelir ve Diğer Burs Durumu ----
    public int NoScholarshipNoWorkPoints { get; set; } = 10;
    public int OnlyLoanPoints { get; set; } = 7;
    public int PartTimeWorkPoints { get; set; } = 5;
    public int HasScholarshipPoints { get; set; } = 2;
    public int FullTimeWorkPoints { get; set; } = 0;

    // ---- F. Akademik Başarı (GANO) ----
    public int Gpa300PlusOrNewPoints { get; set; } = 5;
    public int Gpa250To299Points { get; set; } = 3;
    public int Gpa200To249Points { get; set; } = 1;
    public int GpaBelow200Points { get; set; } = 0;
}
