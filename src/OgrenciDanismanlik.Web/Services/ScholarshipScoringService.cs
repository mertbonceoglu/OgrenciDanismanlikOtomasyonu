using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Services;

public sealed record IncomeBracketRow(
    string Label,
    decimal MinTl,
    decimal? MaxTl,
    int Points);

public sealed record ScoreCategoryBreakdown(
    string Code,
    string Name,
    int EarnedPoints,
    int MaxPoints,
    string Explanation);

public sealed class ScholarshipEvaluationResult
{
    public int TotalScore { get; set; }
    public int MaxPossibleScore => 100;
    public int HouseholdSize { get; set; }
    public decimal PerCapitaIncome { get; set; }
    public decimal PerCapitaToMinWagePercent { get; set; }
    public decimal NetMinimumWage { get; set; }
    public bool HasData { get; set; }
    public List<ScoreCategoryBreakdown> Breakdowns { get; set; } = [];
    public List<IncomeBracketRow> IncomeBrackets { get; set; } = [];
    public List<string> PriorityBadges { get; set; } = [];
    public List<string> EligibilityWarnings { get; set; } = [];
}

/// <summary>
/// Değiştirilebilir 100 Tam Puanlık Yemek / İhtiyaç Bursu Değerlendirme Motoru.
/// Tüm eşik ve puanlar SystemSetting tablosundan dinamik olarak okunur.
/// </summary>
public class ScholarshipScoringService
{
    public List<IncomeBracketRow> BuildIncomeBrackets(SystemSetting s)
    {
        var w = s.NetMinimumWage <= 0 ? 1m : s.NetMinimumWage;
        decimal t1 = Math.Round(w * s.IncomeRatio1Percent / 100m, 2);
        decimal t2 = Math.Round(w * s.IncomeRatio2Percent / 100m, 2);
        decimal t3 = Math.Round(w * s.IncomeRatio3Percent / 100m, 2);
        decimal t4 = Math.Round(w * s.IncomeRatio4Percent / 100m, 2);

        return
        [
            new($"Net Asgari Ücretin %{s.IncomeRatio1Percent}'inden az", 0m, t1, s.IncomeRatio1Points),
            new($"Net Asgari Ücretin %{s.IncomeRatio1Percent} - %{s.IncomeRatio2Percent}'ı arası", t1, t2, s.IncomeRatio2Points),
            new($"Net Asgari Ücretin %{s.IncomeRatio2Percent} - %{s.IncomeRatio3Percent}'ı arası", t2, t3, s.IncomeRatio3Points),
            new($"Net Asgari Ücretin %{s.IncomeRatio3Percent} - %{s.IncomeRatio4Percent}'ı arası", t3, t4, s.IncomeRatio4Points),
            new($"Net Asgari Ücretin %{s.IncomeRatio4Percent}'ından fazla", t4, null, s.IncomeAboveRatio4Points)
        ];
    }

    public ScholarshipEvaluationResult Evaluate(Student student, SystemSetting setting)
    {
        var result = new ScholarshipEvaluationResult
        {
            NetMinimumWage = setting.NetMinimumWage,
            IncomeBrackets = BuildIncomeBrackets(setting)
        };

        var family = student.FamilyInfo;
        var personal = student.PersonalInfo;
        var health = student.HealthInfo;
        var mother = student.Parents.FirstOrDefault(p => p.ParentType == ParentType.Mother);
        var father = student.Parents.FirstOrDefault(p => p.ParentType == ParentType.Father);

        // Öncelikli Gruplar (Doğrudan Hak Sahipliği etiketleri)
        if (health?.IsMartyrOrVeteranChild == true)
            result.PriorityBadges.Add("Şehit / Gazi Yakını (Doğrudan Öncelikli)");
        if (health?.StayedInOrphanage == true)
            result.PriorityBadges.Add("Yetiştirme Yurdu / Devlet Koruması (Doğrudan Öncelikli)");
        if (health?.HasDisability == true && (health.DisabilityPercentage ?? 0) >= 40)
            result.PriorityBadges.Add($"%40+ Resmi Engelli (%{health.DisabilityPercentage})");
        if (health?.IsNationalAthlete == true)
            result.PriorityBadges.Add("Milli Sporcu");
        if (health?.IsDisasterVictim == true)
            result.PriorityBadges.Add("Doğal Afet Mağduru");

        if (family is null && personal is null && health is null)
        {
            result.HasData = false;
            return result;
        }

        result.HasData = true;

        // Aile birey sayısı hesabı: öğrenci (1) + hayatta olan ebeveynler (ebeveyn kaydı yoksa 2 kabul edilir) + toplam kardeş
        int aliveParents = 0;
        if (mother is null) aliveParents++;
        else if (mother.IsAlive) aliveParents++;
        if (father is null) aliveParents++;
        else if (father.IsAlive) aliveParents++;

        int totalSiblings = family?.TotalSiblings ?? 0;
        int householdSize = Math.Max(1, 1 + aliveParents + totalSiblings);
        result.HouseholdSize = householdSize;

        decimal monthlyIncome = family?.FamilyMonthlyIncome
            ?? ((mother?.MonthlyIncome ?? 0m) + (father?.MonthlyIncome ?? 0m));
        decimal perCapita = Math.Round(monthlyIncome / householdSize, 2);
        decimal wage = setting.NetMinimumWage <= 0 ? 1m : setting.NetMinimumWage;
        decimal ratioPercent = Math.Round((perCapita / wage) * 100m, 1);

        result.PerCapitaIncome = perCapita;
        result.PerCapitaToMinWagePercent = ratioPercent;

        // A. Ekonomik Durum ve Kişi Başına Düşen Gelir
        int aPoints;
        string aReason;
        if (ratioPercent < setting.IncomeRatio1Percent)
        {
            aPoints = setting.IncomeRatio1Points;
            aReason = $"Kişi başı {perCapita:C0} (Asgari ücretin %{ratioPercent}'i < %{setting.IncomeRatio1Percent})";
        }
        else if (ratioPercent <= setting.IncomeRatio2Percent)
        {
            aPoints = setting.IncomeRatio2Points;
            aReason = $"Kişi başı {perCapita:C0} (Asgari ücretin %{ratioPercent}'i, %{setting.IncomeRatio1Percent}-%{setting.IncomeRatio2Percent})";
        }
        else if (ratioPercent <= setting.IncomeRatio3Percent)
        {
            aPoints = setting.IncomeRatio3Points;
            aReason = $"Kişi başı {perCapita:C0} (Asgari ücretin %{ratioPercent}'i, %{setting.IncomeRatio2Percent}-%{setting.IncomeRatio3Percent})";
        }
        else if (ratioPercent <= setting.IncomeRatio4Percent)
        {
            aPoints = setting.IncomeRatio4Points;
            aReason = $"Kişi başı {perCapita:C0} (Asgari ücretin %{ratioPercent}'i, %{setting.IncomeRatio3Percent}-%{setting.IncomeRatio4Percent})";
        }
        else
        {
            aPoints = setting.IncomeAboveRatio4Points;
            aReason = $"Kişi başı {perCapita:C0} (Asgari ücretin %{ratioPercent}'i > %{setting.IncomeRatio4Percent})";
        }
        result.Breakdowns.Add(new("A", "Ekonomik Durum (Kişi Başı Gelir)", aPoints, setting.IncomeRatio1Points, aReason));

        // B. Aile ve Sosyal Durum
        int bPoints = 0;
        var bReasons = new List<string>();
        bool motherDead = mother is not null && !mother.IsAlive;
        bool fatherDead = father is not null && !father.IsAlive;

        if ((motherDead && fatherDead) || health?.StayedInOrphanage == true)
        {
            bPoints += setting.BothParentsDeceasedOrOrphanagePoints;
            bReasons.Add(health?.StayedInOrphanage == true ? "Yetiştirme yurdu" : "Anne ve baba vefat");
        }
        else if (motherDead || fatherDead)
        {
            bPoints += setting.OneParentDeceasedPoints;
            bReasons.Add(motherDead ? "Anne vefat" : "Baba vefat");
        }
        else if (family?.ParentsMaritalStatus is ParentsMaritalStatus.Divorced or ParentsMaritalStatus.Separated)
        {
            bPoints += setting.ParentsDivorcedPoints;
            bReasons.Add("Anne-baba ayrı/boşanmış");
        }

        if ((family?.DisabledFamilyMembers ?? DisabledFamilyMembers.None) != DisabledFamilyMembers.None
            || health?.HasDisability == true
            || health?.HasChronicIllness == true)
        {
            bPoints += setting.DisabledFamilyMemberPoints;
            bReasons.Add("Ailede/öğrencide engel veya kronik rahatsızlık");
        }

        bPoints = Math.Min(setting.MaxFamilyPoints, bPoints);
        result.Breakdowns.Add(new("B", "Aile ve Sosyal Durum", bPoints, setting.MaxFamilyPoints,
            bReasons.Count > 0 ? string.Join(", ", bReasons) : "Anne-baba sağ ve birlikte"));

        // C. Barınma ve İkamet Durumu
        int cPoints = 0;
        var cReasons = new List<string>();
        if (family?.FamilyHousingType == FamilyHousingType.Rent)
        {
            cPoints += setting.FamilyRentPoints;
            cReasons.Add("Aile kirada");
        }
        else if (family?.FamilyHousingType == FamilyHousingType.Mortgage)
        {
            cPoints += setting.FamilyMortgagePoints;
            cReasons.Add("Aile kredi ödemeli ev");
        }

        if (personal?.HousingType is HousingType.PrivateDormitory or HousingType.StudentHouseRent or HousingType.Other)
        {
            cPoints += setting.StudentPrivateDormOrRentPoints;
            cReasons.Add("Öğrenci özel yurt/kira evde");
        }
        else if (personal?.HousingType == HousingType.KykDormitory)
        {
            cPoints += setting.StudentKykDormPoints;
            cReasons.Add("Öğrenci KYK yurdunda");
        }
        else
        {
            cPoints += setting.StudentWithFamilyPoints;
            if (personal?.HousingType == HousingType.Home)
                cReasons.Add("Aile yanında ikamet");
        }

        cPoints = Math.Min(setting.MaxHousingPoints, cPoints);
        result.Breakdowns.Add(new("C", "Barınma ve İkamet Durumu", cPoints, setting.MaxHousingPoints,
            cReasons.Count > 0 ? string.Join(", ", cReasons) : "Belirtilmemiş"));

        // D. Okuyan Kardeş Sayısı
        int univSiblings = (family?.SiblingsInUniversityInCity ?? 0) + (family?.SiblingsInUniversityOutOfCity ?? 0);
        int k12Siblings = (family?.SiblingsInPrimaryOrMiddleSchool ?? 0) + (family?.SiblingsInHighSchool ?? 0);
        int univPts = Math.Min(setting.MaxUnivSiblingPoints, univSiblings * setting.UnivSiblingPoints);
        int k12Pts = Math.Min(setting.MaxK12SiblingPoints, k12Siblings * setting.K12SiblingPoints);
        int dPoints = Math.Min(setting.MaxSiblingPoints, univPts + k12Pts);
        result.Breakdowns.Add(new("D", "Okuyan Kardeş Sayısı", dPoints, setting.MaxSiblingPoints,
            $"Üniversite: {univSiblings}, İlk/Orta/Lise: {k12Siblings}"));

        // E. Öğrencinin Gelir ve Diğer Burs Durumu
        bool hasAnyGrant = (family?.ReceivesKykScholarship ?? false)
            || (family?.ReceivesOtherScholarship ?? false)
            || student.OtherScholarships.Count > 0
            || (family?.HasScholarship ?? false);
        bool hasLoan = family?.HasStudentLoan ?? false;
        var workType = family?.WorkType ?? (family?.IsWorking == true ? StudentWorkType.PartTime : StudentWorkType.None);

        int ePoints;
        string eReason;
        if (workType == StudentWorkType.FullTime)
        {
            ePoints = setting.FullTimeWorkPoints;
            eReason = "Sigortalı tam zamanlı çalışıyor";
            result.EligibilityWarnings.Add("Sigortalı tam zamanlı çalışan öğrenciler yönerge gereği yemek bursu kapsamı dışında kalabilir.");
        }
        else if (hasAnyGrant)
        {
            ePoints = setting.HasScholarshipPoints;
            eReason = "KYK veya diğer kurumlardan karşılıksız burs alıyor";
        }
        else if (workType == StudentWorkType.PartTime)
        {
            ePoints = setting.PartTimeWorkPoints;
            eReason = "Kısmi zamanlı (part-time) çalışıyor";
        }
        else if (hasLoan)
        {
            ePoints = setting.OnlyLoanPoints;
            eReason = "Sadece geri ödemeli KYK öğrenim kredisi alıyor";
        }
        else
        {
            ePoints = setting.NoScholarshipNoWorkPoints;
            eReason = "Burs/kredi almıyor ve çalışmıyor";
        }

        if (workType != StudentWorkType.FullTime && (family?.WorkIncome ?? 0) >= setting.NetMinimumWage)
        {
            result.EligibilityWarnings.Add("Öğrencinin kendi çalışma geliri net asgari ücret ve üzerindedir.");
        }

        if (family is not null &&
            family.FamilyAssets.HasFlag(FamilyAssets.RentalHouse) &&
            family.FamilyAssets.HasFlag(FamilyAssets.Car) &&
            (family.FamilyAssets.HasFlag(FamilyAssets.Shop) || family.FamilyAssets.HasFlag(FamilyAssets.SummerHouse)))
        {
            result.EligibilityWarnings.Add("Aile birden fazla ek gayrimenkul ve araca sahip görünüyor (ön eleme kontrolü önerilir).");
        }

        result.Breakdowns.Add(new("E", "Öğrencinin Gelir ve Burs Durumu", ePoints, setting.NoScholarshipNoWorkPoints, eReason));

        // F. Akademik Başarı (GANO)
        int fPoints;
        string fReason;
        if (student.ClassYear == 1 && !student.Gpa.HasValue)
        {
            fPoints = setting.Gpa300PlusOrNewPoints;
            fReason = "1. sınıf yeni kayıt";
        }
        else if (student.Gpa >= 3.00m)
        {
            fPoints = setting.Gpa300PlusOrNewPoints;
            fReason = $"GANO {student.Gpa:0.00} (3.00 - 4.00)";
        }
        else if (student.Gpa >= 2.50m)
        {
            fPoints = setting.Gpa250To299Points;
            fReason = $"GANO {student.Gpa:0.00} (2.50 - 2.99)";
        }
        else if (student.Gpa >= 2.00m)
        {
            fPoints = setting.Gpa200To249Points;
            fReason = $"GANO {student.Gpa:0.00} (2.00 - 2.49)";
        }
        else
        {
            fPoints = setting.GpaBelow200Points;
            fReason = student.Gpa.HasValue ? $"GANO {student.Gpa:0.00} (< 2.00)" : "GANO yok";
        }
        result.Breakdowns.Add(new("F", "Akademik Başarı (GANO)", fPoints, setting.Gpa300PlusOrNewPoints, fReason));

        result.TotalScore = Math.Clamp(aPoints + bPoints + cPoints + dPoints + ePoints + fPoints, 0, 100);
        return result;
    }
}
