using ClosedXML.Excel;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;

namespace OgrenciDanismanlik.Web.Services;

public class ExcelExportService
{
    public byte[] ExportStudents(
        IReadOnlyList<StudentWithEvaluation> rows,
        SystemSetting setting,
        StudentFilterModel? filter = null,
        bool includeAdvisorColumn = false)
    {
        filter ??= new StudentFilterModel();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Öğrenci Listesi");

        var columns = BuildStudentColumns(filter, includeAdvisorColumn);

        // 1. Satır: İnce rapor ve dönem bilgi bandı (tek sayfada kompakt yapı)
        var bannerRange = ws.Range(1, 1, 1, columns.Count);
        bannerRange.Merge();
        bannerRange.FirstCell().Value =
            $"Selçuk Üniversitesi • Bilgisayar Mühendisliği | {setting.AcademicYear} {setting.SemesterName} | Net Asgari Ücret: {setting.NetMinimumWage:N2} TL | Tarih: {DateTime.Now:dd.MM.yyyy HH:mm} | Kayıt: {rows.Count}";
        bannerRange.Style.Font.Bold = true;
        bannerRange.Style.Font.FontSize = 9.5;
        bannerRange.Style.Font.FontColor = XLColor.FromHtml("#0c2344");
        bannerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#eef2f6");
        bannerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(1).Height = 22;

        // 2. Satır: Tablo başlıkları
        for (int c = 0; c < columns.Count; c++)
        {
            var cell = ws.Cell(2, c + 1);
            cell.Value = columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0c2344");
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        ws.Row(2).Height = 22;

        int r = 3;
        int index = 1;
        foreach (var item in rows)
        {
            for (int c = 0; c < columns.Count; c++)
            {
                ws.Cell(r, c + 1).Value = columns[c].Selector(item, index);
            }
            r++;
            index++;
        }

        ws.SheetView.FreezeRows(2);
        ws.Range(2, 1, Math.Max(2, r - 1), columns.Count).SetAutoFilter();
        ws.Columns(1, columns.Count).AdjustToContents(8, 38);

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static List<(string Header, Func<StudentWithEvaluation, int, XLCellValue> Selector)> BuildStudentColumns(
        StudentFilterModel filter,
        bool includeAdvisorColumn)
    {
        var cols = new List<(string Header, Func<StudentWithEvaluation, int, XLCellValue> Selector)>
        {
            ("Sıra", (_, i) => i),
            ("Öğrenci No", (x, _) => x.Student.StudentNumber),
            ("Adı Soyadı", (x, _) => x.Student.FullName),
            ("Sınıf", (x, _) => $"{x.Student.ClassYear}. Sınıf"),
            ("Öğretim", (x, _) => x.Student.EducationType == EducationType.Evening ? "İ.Ö." : "N.Ö."),
            ("GANO", (x, _) => x.Student.Gpa.HasValue ? x.Student.Gpa.Value.ToString("0.00") : "-")
        };

        if (includeAdvisorColumn)
            cols.Add(("Danışman", (x, _) => x.Student.CurrentAdvisor?.DisplayName ?? "-"));

        cols.Add(("Telefon", (x, _) => x.Student.PersonalInfo?.Phone ?? "-"));
        cols.Add(("E-posta", (x, _) => x.Student.PersonalInfo?.Email ?? x.Student.User?.Email ?? "-"));

        bool showStatus = !string.Equals(filter.Status, "active", StringComparison.OrdinalIgnoreCase) || filter.CanGraduate.HasValue;
        bool showScholarship =
            string.Equals(filter.SortBy, "score_desc", StringComparison.OrdinalIgnoreCase) ||
            filter.MinScore.HasValue ||
            filter.MaxScore.HasValue ||
            filter.MaxFamilyIncome.HasValue ||
            filter.MinStudyingSiblings.HasValue ||
            filter.HousingType.HasValue ||
            filter.FamilyHousingType.HasValue ||
            filter.WorkType.HasValue ||
            !string.IsNullOrWhiteSpace(filter.ScholarshipFilter);

        bool showBirthPlace = !string.IsNullOrWhiteSpace(filter.BirthPlace);
        bool showFamilyCity = !string.IsNullOrWhiteSpace(filter.FamilyCity);
        bool showBlood = filter.BloodType.HasValue;
        bool showDisability = filter.HasOfficialDisability.HasValue;
        bool showNonReported = filter.HasNonReportedIssue.HasValue;
        bool showChronic = filter.HasChronicIllness.HasValue;
        bool showMartyr = filter.IsMartyrOrVeteranChild.HasValue;
        bool showOrphanage = filter.StayedInOrphanage.HasValue;

        if (showStatus)
        {
            cols.Add(("Akademik Durum", (x, _) =>
                x.Student.CanGraduate && x.Student.Status == StudentStatus.Active
                    ? "Mezun Olabilir"
                    : x.Student.Status.GetDisplayName()));
        }

        if (showScholarship)
        {
            cols.Add(("Burs Puanı (100)", (x, _) => x.Evaluation.HasData ? x.Evaluation.TotalScore : "-"));
            cols.Add(("Kişi Başı Gelir (TL)", (x, _) => x.Evaluation.HasData ? x.Evaluation.PerCapitaIncome.ToString("N2") : "-"));
            cols.Add(("Aile Geliri (TL)", (x, _) => x.Student.FamilyInfo?.FamilyMonthlyIncome?.ToString("N2") ?? "-"));
            cols.Add(("Okuyan Kardeş", (x, _) => CountStudyingSiblings(x.Student.FamilyInfo)));
            cols.Add(("Barınma Durumu", (x, _) => x.Student.PersonalInfo?.HousingType?.GetDisplayName() ?? "-"));

            if (filter.FamilyHousingType.HasValue)
                cols.Add(("Aile Ev Durumu", (x, _) => x.Student.FamilyInfo?.FamilyHousingType?.GetDisplayName() ?? "-"));

            cols.Add(("Mevcut Burs / Kredi", (x, _) => FormatScholarshipSummary(x.Student)));
            cols.Add(("Aile Özel Durumu", (x, _) => FormatFamilySpecialSummary(x.Student)));
        }

        if (showBirthPlace)
            cols.Add(("Doğum Yeri", (x, _) => x.Student.PersonalInfo?.BirthPlace ?? "-"));

        if (showFamilyCity)
            cols.Add(("Aile İli", (x, _) => x.Student.FamilyInfo?.FamilyCity ?? "-"));

        if (showBlood)
            cols.Add(("Kan Grubu", (x, _) => x.Student.PersonalInfo?.BloodType?.GetDisplayName() ?? "-"));

        if (showDisability)
            cols.Add(("Resmi Engel", (x, _) => x.Student.HealthInfo?.HasDisability == true
                ? $"%{x.Student.HealthInfo.DisabilityPercentage} - {x.Student.HealthInfo.DisabilityDescription}"
                : "Yok"));

        if (showNonReported)
            cols.Add(("Raporsuz Özel Durum", (x, _) => x.Student.HealthInfo?.HasNonReportedIssue == true
                ? (x.Student.HealthInfo.NonReportedIssueDescription ?? "Var")
                : "Yok"));

        if (showChronic)
            cols.Add(("Kronik Hastalık", (x, _) => x.Student.HealthInfo?.HasChronicIllness == true
                ? (x.Student.HealthInfo.ChronicIllnessDescription ?? "Var")
                : "Yok"));

        if (showMartyr)
            cols.Add(("Şehit / Gazi Yakını", (x, _) => x.Student.HealthInfo?.IsMartyrOrVeteranChild == true ? "Evet" : "Hayır"));

        if (showOrphanage)
            cols.Add(("Yetiştirme Yurdu", (x, _) => x.Student.HealthInfo?.StayedInOrphanage == true ? "Evet" : "Hayır"));

        bool hasOptionalColumns = showStatus || showScholarship || showBirthPlace || showFamilyCity ||
                                  showBlood || showDisability || showNonReported || showChronic ||
                                  showMartyr || showOrphanage;

        if (filter.FormCompleted.HasValue || !hasOptionalColumns)
            cols.Add(("Form Durumu", (x, _) => x.Student.FormCompletedAt.HasValue ? "Onaylı" : "Bekliyor"));

        return cols;
    }

    private static int CountStudyingSiblings(StudentFamilyInfo? f) =>
        (f?.SiblingsInPrimaryOrMiddleSchool ?? 0) +
        (f?.SiblingsInHighSchool ?? 0) +
        (f?.SiblingsInUniversityInCity ?? 0) +
        (f?.SiblingsInUniversityOutOfCity ?? 0);

    private static string FormatScholarshipSummary(Student s)
    {
        var f = s.FamilyInfo;
        if (f is null) return "-";

        var parts = new List<string>();
        if (f.ReceivesKykScholarship)
            parts.Add(f.KykScholarshipAmount.HasValue ? $"KYK Bursu ({f.KykScholarshipAmount:N0} TL)" : "KYK Bursu");
        if (f.HasStudentLoan)
            parts.Add(f.StudentLoanAmount.HasValue ? $"KYK Kredisi ({f.StudentLoanAmount:N0} TL)" : "KYK Kredisi");

        decimal otherAmount = f.ReceivesOtherScholarship
            ? (f.OtherScholarshipAmount ?? 0m)
            : s.OtherScholarships.Sum(g => g.MonthlyAmount);
        if (otherAmount > 0)
            parts.Add($"Diğer Burs ({otherAmount:N0} TL)");

        if (f.WorkType != StudentWorkType.None)
            parts.Add(f.WorkType.GetDisplayName());

        return parts.Count > 0 ? string.Join(", ", parts) : "Yok";
    }

    private static string FormatFamilySpecialSummary(Student s)
    {
        var parts = new List<string>();
        var mother = s.Parents.FirstOrDefault(x => x.ParentType == ParentType.Mother);
        var father = s.Parents.FirstOrDefault(x => x.ParentType == ParentType.Father);

        if (mother is { IsAlive: false }) parts.Add("Anne Vefat");
        if (father is { IsAlive: false }) parts.Add("Baba Vefat");
        if (s.FamilyInfo?.ParentsMaritalStatus == ParentsMaritalStatus.Divorced) parts.Add("Boşanmış");
        else if (s.FamilyInfo?.ParentsMaritalStatus == ParentsMaritalStatus.Separated) parts.Add("Ayrı");

        if (s.FamilyInfo is { DisabledFamilyMembers: not DisabledFamilyMembers.None })
            parts.Add("Ailede Engelli");
        if (s.HealthInfo?.StayedInOrphanage == true)
            parts.Add("Yetiştirme Yurdu");

        return parts.Count > 0 ? string.Join(", ", parts) : "-";
    }

    public byte[] ExportMeetings(IReadOnlyList<AdvisorNote> notes)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Görüşme Kayıtları");

        string[] headers =
        [
            "Görüşme Tarihi", "Öğrenci No", "Öğrenci Adı Soyadı", "Sınıf",
            "Kategori", "Görüşme Konusu", "Görüşme Özeti / Notu",
            "Notu Yazan Danışman"
        ];

        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0c2344");
        }

        int r = 2;
        foreach (var n in notes)
        {
            int col = 1;
            ws.Cell(r, col++).Value = n.MeetingDate.ToString("dd.MM.yyyy HH:mm");
            ws.Cell(r, col++).Value = n.Student.StudentNumber;
            ws.Cell(r, col++).Value = n.Student.FullName;
            ws.Cell(r, col++).Value = $"{n.Student.ClassYear}. Sınıf";
            ws.Cell(r, col++).Value = n.Category.GetDisplayName();
            ws.Cell(r, col++).Value = string.IsNullOrWhiteSpace(n.Subject) ? "-" : n.Subject;
            ws.Cell(r, col++).Value = n.Content;
            ws.Cell(r, col++).Value = string.IsNullOrWhiteSpace(n.AuthorName) ? n.Author.DisplayName : n.AuthorName;
            r++;
        }

        ws.SheetView.FreezeRows(1);
        ws.Range(1, 1, Math.Max(1, r - 1), headers.Length).SetAutoFilter();
        ws.Columns().AdjustToContents(10, 55);

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
