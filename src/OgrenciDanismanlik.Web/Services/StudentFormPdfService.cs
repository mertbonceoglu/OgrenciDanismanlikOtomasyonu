using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using PdfSharp.Fonts;
using PdfUnit = MigraDoc.DocumentObjectModel.Unit;

namespace OgrenciDanismanlik.Web.Services;

/// <summary>
/// Selçuk Üniversitesi Teknoloji Fakültesi resmi TF-ÖİŞL-13 Öğrenci Bilgi Formu
/// şablonuna uygun, elden teslim edilebilir tek sayfa A4 PDF üretir (%100 managed PDFsharp-MigraDoc).
/// </summary>
public class StudentFormPdfService(IWebHostEnvironment env)
{
    private static readonly object FontLock = new();
    private static bool _fontConfigured;

    private static void EnsureFontResolver()
    {
        if (_fontConfigured) return;
        lock (FontLock)
        {
            if (_fontConfigured) return;
            GlobalFontSettings.FontResolver ??= new SystemFontResolver();
            _fontConfigured = true;
        }
    }

    private static string Box(bool checkedFlag) => checkedFlag ? "[X]" : "[  ]";

    public byte[] GenerateOfficialFormPdf(Student student)
    {
        EnsureFontResolver();

        var p = student.PersonalInfo;
        var h = student.HealthInfo;
        var f = student.FamilyInfo;
        var mother = student.Parents.FirstOrDefault(x => x.ParentType == ParentType.Mother);
        var father = student.Parents.FirstOrDefault(x => x.ParentType == ParentType.Father);

        string logoPath = Path.Combine(env.WebRootPath, "images", "selcuk_logo.png");
        string? photoPath = null;
        if (!string.IsNullOrWhiteSpace(p?.PhotoPath))
        {
            var candidate = Path.Combine(env.WebRootPath, p.PhotoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
                photoPath = candidate;
        }

        var facultyTitle = (student.Department?.Parent?.Name ?? "TEKNOLOJİ FAKÜLTESİ").ToUpper();
        var deptName = student.Department?.Name ?? "Bilgisayar Mühendisliği";

        var doc = new Document();
        doc.Info.Title = $"Öğrenci Bilgi Formu - {student.StudentNumber}";
        doc.Info.Author = "Selçuk Üniversitesi Teknoloji Fakültesi";

        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = "AppFont";
        normal.Font.Size = 7.2;
        normal.Font.Color = Colors.Black;

        var section = doc.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = PdfUnit.FromMillimeter(9);
        section.PageSetup.BottomMargin = PdfUnit.FromMillimeter(9);
        section.PageSetup.LeftMargin = PdfUnit.FromMillimeter(10);
        section.PageSetup.RightMargin = PdfUnit.FromMillimeter(10);

        // 1. Üst Antet Tablosu (3 Sütun = toplam 190mm)
        var headerTable = section.AddTable();
        headerTable.Borders.Width = 0.6;
        headerTable.Borders.Color = Colors.Black;
        headerTable.AddColumn(PdfUnit.FromMillimeter(22));
        headerTable.AddColumn(PdfUnit.FromMillimeter(118));
        headerTable.AddColumn(PdfUnit.FromMillimeter(50));

        var hRow = headerTable.AddRow();
        hRow.VerticalAlignment = VerticalAlignment.Center;

        if (File.Exists(logoPath))
        {
            try
            {
                var img = hRow.Cells[0].AddParagraph().AddImage(logoPath);
                img.LockAspectRatio = true;
                img.Height = PdfUnit.FromMillimeter(13);
                hRow.Cells[0].Format.Alignment = ParagraphAlignment.Center;
            }
            catch
            {
                hRow.Cells[0].AddParagraph("S.Ü.").Format.Font.Bold = true;
            }
        }
        else
        {
            hRow.Cells[0].AddParagraph("S.Ü.").Format.Font.Bold = true;
        }

        var titlePara = hRow.Cells[1].AddParagraph();
        titlePara.Format.Alignment = ParagraphAlignment.Center;
        titlePara.Format.Font.Bold = true;
        titlePara.Format.Font.Size = 8.2;
        titlePara.AddText($"T.C.\nSELÇUK ÜNİVERSİTESİ\n{facultyTitle} DEKANLIĞI");

        var metaPara = hRow.Cells[2].AddParagraph();
        metaPara.Format.Font.Size = 6.8;
        metaPara.Format.SpaceBefore = 1;
        metaPara.Format.SpaceAfter = 1;
        metaPara.AddFormattedText("Doküman No: ", TextFormat.Bold);
        metaPara.AddText("TF-ÖİŞL-13\n");
        metaPara.AddFormattedText("Revizyon Tarihi: ", TextFormat.Bold);
        metaPara.AddText("03.08.2026\n");
        metaPara.AddFormattedText("Sayfa No: ", TextFormat.Bold);
        metaPara.AddText("1 / 1");

        var spacer = section.AddParagraph();
        spacer.Format.Font.Size = 3;
        spacer.Format.SpaceAfter = 2;

        // 2. Ana Form Tablosu (5 Sütun = toplam 190mm)
        var tbl = section.AddTable();
        tbl.Borders.Width = 0.5;
        tbl.Borders.Color = Colors.Black;
        tbl.Rows.LeftIndent = 0;
        tbl.TopPadding = PdfUnit.FromMillimeter(0.9);
        tbl.BottomPadding = PdfUnit.FromMillimeter(0.9);
        tbl.LeftPadding = PdfUnit.FromMillimeter(1.4);
        tbl.RightPadding = PdfUnit.FromMillimeter(1.4);

        tbl.AddColumn(PdfUnit.FromMillimeter(36)); // Etiket 1 / ANNE-BABA başlık
        tbl.AddColumn(PdfUnit.FromMillimeter(46)); // Değer 1
        tbl.AddColumn(PdfUnit.FromMillimeter(33)); // Etiket 2
        tbl.AddColumn(PdfUnit.FromMillimeter(49)); // Değer 2
        tbl.AddColumn(PdfUnit.FromMillimeter(26)); // FOTO sütunu

        var labelBg = Color.FromRgb(241, 245, 249);
        var headBg = Color.FromRgb(230, 239, 248);

        // Başlık satırı
        var titleRow = tbl.AddRow();
        titleRow.Shading.Color = headBg;
        titleRow.VerticalAlignment = VerticalAlignment.Center;
        titleRow.Cells[0].MergeRight = 1;
        var pForm = titleRow.Cells[0].AddParagraph("ÖĞRENCİ BİLGİ FORMU");
        pForm.Format.Font.Bold = true;
        pForm.Format.Font.Size = 8.5;

        SetLabel(titleRow.Cells[2], "TARİH:", headBg, ParagraphAlignment.Right);
        titleRow.Cells[3].MergeRight = 1;
        titleRow.Cells[3].AddParagraph((student.FormCompletedAt ?? DateTime.Now).ToString("dd.MM.yyyy"));

        // 1-5. satırlar (sağda FOTO sütunu birleştirilmiş)
        var r1 = tbl.AddRow();
        SetLabel(r1.Cells[0], "ADI SOYADI", labelBg);
        r1.Cells[1].AddParagraph(student.FullName.ToUpper());
        SetLabel(r1.Cells[2], "SINIFI / DURUM", labelBg);
        r1.Cells[3].AddParagraph($"{student.ClassYear}. Sınıf ({(student.CanGraduate ? "Mezun Olabilir" : student.Status.GetDisplayName())})");

        r1.Cells[4].MergeDown = 4;
        r1.Cells[4].VerticalAlignment = VerticalAlignment.Center;
        r1.Cells[4].Format.Alignment = ParagraphAlignment.Center;
        if (photoPath is not null)
        {
            try
            {
                var stuImg = r1.Cells[4].AddParagraph().AddImage(photoPath);
                stuImg.LockAspectRatio = true;
                stuImg.Width = PdfUnit.FromMillimeter(22);
                stuImg.Height = PdfUnit.FromMillimeter(27);
            }
            catch
            {
                r1.Cells[4].AddParagraph("FOTO");
            }
        }
        else
        {
            r1.Cells[4].AddParagraph("FOTO");
        }

        var r2 = tbl.AddRow();
        SetLabel(r2.Cells[0], "ÖĞRENCİ NO", labelBg);
        r2.Cells[1].AddParagraph(student.StudentNumber);
        SetLabel(r2.Cells[2], "KAN GRUBU", labelBg);
        r2.Cells[3].AddParagraph(p?.BloodType?.GetDisplayName() ?? "-");

        var r3 = tbl.AddRow();
        SetLabel(r3.Cells[0], "BÖLÜMÜ", labelBg);
        r3.Cells[1].AddParagraph(deptName);
        SetLabel(r3.Cells[2], "ÖĞRETİM TÜRÜ", labelBg);
        r3.Cells[3].AddParagraph($"{Box(student.EducationType == EducationType.Normal)} N.Ö.   {Box(student.EducationType == EducationType.Evening)} İ.Ö.");

        var r4 = tbl.AddRow();
        SetLabel(r4.Cells[0], "CEP TEL NO", labelBg);
        r4.Cells[1].AddParagraph(p?.Phone ?? "-");
        SetLabel(r4.Cells[2], "E-POSTA", labelBg);
        r4.Cells[3].AddParagraph(p?.Email ?? "-");

        var r5 = tbl.AddRow();
        SetLabel(r5.Cells[0], "DOĞUM YERİ / TARİHİ", labelBg);
        r5.Cells[1].AddParagraph($"{p?.BirthPlace ?? "-"} / {p?.BirthDate?.ToString("dd.MM.yyyy") ?? "-"}");
        SetLabel(r5.Cells[2], "GANO", labelBg);
        r5.Cells[3].AddParagraph(student.Gpa.HasValue ? student.Gpa.Value.ToString("0.00") : "-");

        // Tam genişlik satırları
        var housingLine =
            $"{Box(p?.HousingType == HousingType.Home)} EV  " +
            $"{Box(p?.HousingType == HousingType.KykDormitory)} KYK YURDU  " +
            $"{Box(p?.HousingType == HousingType.PrivateDormitory)} ÖZEL YURT  " +
            $"{Box(p?.HousingType == HousingType.StudentHouseRent)} ÖĞRENCİ EVİ  " +
            $"{Box(p?.HousingType == HousingType.Other)} DİĞER" +
            (p?.HousingType == HousingType.Other && !string.IsNullOrWhiteSpace(p.HousingTypeOther) ? $" ({p.HousingTypeOther})" : "") +
            $" | İkamet: {p?.Address ?? "-"}";
        AddFullRow(tbl, "ADRESİ (BARINMA)", housingLine, labelBg);

        AddFullRow(tbl, "AİLENİN EV ADRESİ VE TEL",
            $"İl: {f?.FamilyCity ?? "-"} | Adres: {f?.FamilyAddress ?? "-"} | Tel: {f?.FamilyPhone ?? "-"}", labelBg);

        AddFullRow(tbl, "ÖNCEKİ MEZUN OLDUĞU OKUL", p?.PreviousSchool ?? "-", labelBg);

        var officialDis = h?.HasDisability == true
            ? $"{Box(false)} YOK   {Box(true)} %{h.DisabilityPercentage ?? 0} ORANINDA {h.DisabilityDescription} ENGELLİYİM."
            : $"{Box(true)} YOK   {Box(false)} % ..... ORANINDA .......... ENGELLİYİM.";
        AddFullRow(tbl, "ENGEL DURUMU (RESMİ)", officialDis, labelBg);

        var nonRep = h?.HasNonReportedIssue == true
            ? $"{Box(true)} VAR: {h.NonReportedIssueDescription}"
            : $"{Box(true)} YOK   {Box(false)} VAR (Tahtayı görememe, işitme vb.)";
        AddFullRow(tbl, "RAPORSUZ ÖZEL DURUM", nonRep, labelBg);

        var chronic = h?.HasChronicIllness == true
            ? $"{Box(false)} YOK   {Box(true)} VAR: {h.ChronicIllnessDescription}"
            : $"{Box(true)} YOK   {Box(false)} VAR";
        AddFullRow(tbl, "KRONİK HASTALIK", chronic, labelBg);

        var rSpecial = tbl.AddRow();
        SetLabel(rSpecial.Cells[0], "ŞEHİT / GAZİ ÇOCUĞU", labelBg);
        rSpecial.Cells[1].AddParagraph($"{Box(h?.IsMartyrOrVeteranChild == true)} EVET   {Box(h?.IsMartyrOrVeteranChild != true)} HAYIR");
        SetLabel(rSpecial.Cells[2], "YETİŞTİRME YURDU", labelBg);
        rSpecial.Cells[3].MergeRight = 1;
        rSpecial.Cells[3].AddParagraph($"{Box(h?.StayedInOrphanage == true)} EVET   {Box(h?.StayedInOrphanage != true)} HAYIR");

        // ANNE ve BABA
        AddParentBlock(tbl, "ANNE", mother, labelBg);
        AddParentBlock(tbl, "BABA", father, labelBg);

        // Aile & Sosyoekonomik
        AddFullRow(tbl, "ANNE-BABA BİRLİKTELİĞİ",
            $"{Box(f?.ParentsMaritalStatus == ParentsMaritalStatus.Together)} BİRLİKTE   " +
            $"{Box(f?.ParentsMaritalStatus == ParentsMaritalStatus.Divorced)} BOŞANMIŞ   " +
            $"{Box(f?.ParentsMaritalStatus == ParentsMaritalStatus.Separated)} AYRI", labelBg);

        var dfm = f?.DisabledFamilyMembers ?? DisabledFamilyMembers.None;
        AddFullRow(tbl, "AİLEDE ENGELLİ BİREY",
            $"{Box(dfm == DisabledFamilyMembers.None)} YOK   " +
            $"{Box(dfm.HasFlag(DisabledFamilyMembers.Mother))} ANNE   " +
            $"{Box(dfm.HasFlag(DisabledFamilyMembers.Father))} BABA   " +
            $"{Box(dfm.HasFlag(DisabledFamilyMembers.Sibling))} KARDEŞ: {f?.DisabledSiblingNote ?? ""}", labelBg);

        AddFullRow(tbl, "AİLE ORTALAMA AYLIK GELİRİ",
            f?.FamilyMonthlyIncome.HasValue == true ? $"{f.FamilyMonthlyIncome.Value:N2} TL" : "-", labelBg);

        AddFullRow(tbl, "AİLENİN OTURDUĞU EV",
            $"{Box(f?.FamilyHousingType == FamilyHousingType.OwnHouse)} KENDİ EVİ   " +
            $"{Box(f?.FamilyHousingType == FamilyHousingType.RentFree)} LOJMAN/YAKIN EVİ   " +
            $"{Box(f?.FamilyHousingType == FamilyHousingType.Mortgage)} KREDİLİ EV   " +
            $"{Box(f?.FamilyHousingType == FamilyHousingType.Rent)} KİRA", labelBg);

        var fa = f?.FamilyAssets ?? FamilyAssets.None;
        AddFullRow(tbl, "SAHİP OLUNAN MÜLKLER",
            $"{Box(fa.HasFlag(FamilyAssets.SummerHouse))} YAZLIK EV   " +
            $"{Box(fa.HasFlag(FamilyAssets.Shop))} DÜKKÂN   " +
            $"{Box(fa.HasFlag(FamilyAssets.RentalHouse))} KİRA GETİREN EV   " +
            $"{Box(fa.HasFlag(FamilyAssets.Car))} ARABA", labelBg);

        // Kardeş Sayısı (5 satır)
        AddSiblingRow(tbl, "KARDEŞ SAYISI", "Okul Öncesi, İlköğretim ve Ortaokulda Okuyan Kardeş Sayısı", f?.SiblingsInPrimaryOrMiddleSchool ?? 0, labelBg, isFirst: true);
        AddSiblingRow(tbl, null, "Lise ve Açık Öğretimde Okuyan Kardeş Sayısı", f?.SiblingsInHighSchool ?? 0, labelBg, isFirst: false);
        AddSiblingRow(tbl, null, "Üniversite (Kent İçi) Okuyan Kardeş Sayısı", f?.SiblingsInUniversityInCity ?? 0, labelBg, isFirst: false);
        AddSiblingRow(tbl, null, "Üniversite (Kent Dışı) Okuyan Kardeş Sayısı", f?.SiblingsInUniversityOutOfCity ?? 0, labelBg, isFirst: false);
        AddSiblingRow(tbl, null, "Toplam Kardeş Sayısı", f?.TotalSiblings ?? 0, labelBg, isFirst: false);

        // Burs, Öğrenim Kredisi, Çalışma
        decimal otherAmt = (f?.ReceivesOtherScholarship == true ? f.OtherScholarshipAmount ?? 0m : 0m)
            + student.OtherScholarships.Sum(g => g.MonthlyAmount);
        bool hasAnyGrant = (f?.ReceivesKykScholarship ?? false) || (f?.ReceivesOtherScholarship ?? false) || student.OtherScholarships.Any() || (f?.HasScholarship ?? false);

        var grantParts = new List<string>();
        if (f?.ReceivesKykScholarship == true)
            grantParts.Add($"KYK Bursu: {f.KykScholarshipAmount ?? 0:N0} TL");
        if (otherAmt > 0 || f?.ReceivesOtherScholarship == true)
            grantParts.Add($"Diğer Kurum/Vakıf: {otherAmt:N0} TL");
        if (grantParts.Count == 0 && (f?.HasScholarship ?? false))
            grantParts.Add($"{f.ScholarshipAmount ?? 0:N0} TL");

        string grantDetail = hasAnyGrant
            ? $"{Box(true)} EVET ({string.Join(" | ", grantParts)})   {Box(false)} HAYIR"
            : $"{Box(false)} EVET   {Box(true)} HAYIR";
        AddFullRow(tbl, "BURS ALIYOR MUSUNUZ?", grantDetail, labelBg);

        AddFullRow(tbl, "ÖĞRENİM KREDİSİ",
            f?.HasStudentLoan == true
                ? $"{Box(true)} EVET (Miktar: {f.StudentLoanAmount ?? 0:N0} TL)   {Box(false)} HAYIR"
                : $"{Box(false)} EVET   {Box(true)} HAYIR", labelBg);

        var wt = f?.WorkType ?? (f?.IsWorking == true ? StudentWorkType.PartTime : StudentWorkType.None);
        AddFullRow(tbl, "ÇALIŞIYOR MUSUNUZ?",
            wt != StudentWorkType.None
                ? $"{Box(true)} EVET ({wt.GetDisplayName()} • Gelir: {f?.WorkIncome ?? 0:N0} TL)   {Box(false)} HAYIR"
                : $"{Box(false)} EVET   {Box(true)} HAYIR", labelBg);

        // Beyan ve İmza
        var signRow = tbl.AddRow();
        signRow.Height = PdfUnit.FromMillimeter(11);
        signRow.Cells[0].MergeRight = 3;
        signRow.Cells[0].Shading.Color = Color.FromRgb(248, 250, 252);
        signRow.Cells[0].VerticalAlignment = VerticalAlignment.Center;
        signRow.Cells[0].AddParagraph(
            "\"Yukarıda yer alan bilgilerin tarafımdan doğru ve eksiksiz olarak doldurulduğunu beyan ederim.\"\n" +
            $"Beyan Tarihi: {(student.FormCompletedAt?.ToString("dd.MM.yyyy HH:mm") ?? "Henüz Onaylanmadı")}");

        signRow.Cells[4].Format.Alignment = ParagraphAlignment.Center;
        var signP = signRow.Cells[4].AddParagraph("İMZA");
        signP.Format.Font.Bold = true;

        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();

        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private static void SetLabel(Cell cell, string text, Color bg, ParagraphAlignment align = ParagraphAlignment.Left)
    {
        cell.Shading.Color = bg;
        cell.VerticalAlignment = VerticalAlignment.Center;
        var para = cell.AddParagraph(text);
        para.Format.Font.Bold = true;
        para.Format.Alignment = align;
    }

    private static void AddFullRow(Table tbl, string label, string value, Color bg)
    {
        var row = tbl.AddRow();
        SetLabel(row.Cells[0], label, bg);
        row.Cells[1].MergeRight = 3;
        row.Cells[1].VerticalAlignment = VerticalAlignment.Center;
        row.Cells[1].AddParagraph(value);
    }

    private static void AddSiblingRow(Table tbl, string? title, string label, int count, Color bg, bool isFirst)
    {
        var row = tbl.AddRow();
        if (isFirst && title is not null)
        {
            row.Cells[0].MergeDown = 4;
            SetLabel(row.Cells[0], title, bg);
        }
        row.Cells[1].MergeRight = 2;
        row.Cells[1].AddParagraph(label);
        row.Cells[4].Format.Alignment = ParagraphAlignment.Center;
        var cp = row.Cells[4].AddParagraph(count.ToString());
        cp.Format.Font.Bold = true;
    }

    private static void AddParentBlock(Table tbl, string roleName, StudentParent? parent, Color bg)
    {
        var subBg = Color.FromRgb(248, 250, 252);

        var r1 = tbl.AddRow();
        r1.Cells[0].MergeDown = 5;
        SetLabel(r1.Cells[0], roleName, bg, ParagraphAlignment.Center);
        SetLabel(r1.Cells[1], "ADI SOYADI", subBg);
        r1.Cells[2].MergeRight = 2;
        r1.Cells[2].AddParagraph(parent?.FullName ?? "-");

        var r2 = tbl.AddRow();
        SetLabel(r2.Cells[1], "CEP TEL NO", subBg);
        r2.Cells[2].MergeRight = 2;
        r2.Cells[2].AddParagraph(parent?.Phone ?? "-");

        var r3 = tbl.AddRow();
        SetLabel(r3.Cells[1], "ÇALIŞMA / MESLEĞİ", subBg);
        var empLabel = parent?.EmploymentStatus?.GetDisplayName() ?? "-";
        var occLabel = parent?.EmploymentStatus == ParentEmploymentStatus.Working && !string.IsNullOrWhiteSpace(parent.Occupation)
            ? $"{empLabel} ({parent.Occupation})"
            : empLabel;
        r3.Cells[2].AddParagraph(occLabel);
        SetLabel(r3.Cells[3], "SOSYAL GÜVENCE", subBg);
        r3.Cells[4].AddParagraph(parent?.HasSocialSecurity == true ? "[X] VAR  [ ] YOK" : "[ ] VAR  [X] YOK");

        var r4 = tbl.AddRow();
        SetLabel(r4.Cells[1], "İŞ YERİNİN ADI", subBg);
        r4.Cells[2].AddParagraph(parent?.EmploymentStatus == ParentEmploymentStatus.Working ? (parent.Workplace ?? "-") : "-");
        SetLabel(r4.Cells[3], "AYLIK GELİRİ (TL)", subBg);
        r4.Cells[4].AddParagraph(parent?.MonthlyIncome.HasValue == true ? $"{parent.MonthlyIncome:N2} TL" : "-");

        var r5 = tbl.AddRow();
        SetLabel(r5.Cells[1], "ÖĞRENİM DURUMU", subBg);
        r5.Cells[2].MergeRight = 2;
        r5.Cells[2].AddParagraph(parent?.EducationLevel?.GetDisplayName() ?? "-");

        var r6 = tbl.AddRow();
        SetLabel(r6.Cells[1], "HAYATTA OLMA DURUMU", subBg);
        r6.Cells[2].MergeRight = 2;
        r6.Cells[2].AddParagraph(
            parent is null
                ? $"{Box(true)} SAĞ   {Box(false)} ..... YILINDA VEFAT ETTİ."
                : parent.IsAlive
                    ? $"{Box(true)} SAĞ   {Box(false)} ..... YILINDA VEFAT ETTİ."
                    : $"{Box(false)} SAĞ   {Box(true)} {parent.DeathYear?.ToString() ?? "...."} YILINDA VEFAT ETTİ.");
    }

    private sealed class SystemFontResolver : IFontResolver
    {
        private static readonly string[] RegularPaths =
        [
            @"C:\Windows\Fonts\arial.ttf",
            @"C:\Windows\Fonts\segoeui.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
        ];

        private static readonly string[] BoldPaths =
        [
            @"C:\Windows\Fonts\arialbd.ttf",
            @"C:\Windows\Fonts\segoeuib.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
        ];

        public byte[]? GetFont(string faceName)
        {
            var candidates = faceName.EndsWith("-Bold", StringComparison.OrdinalIgnoreCase)
                ? BoldPaths
                : RegularPaths;

            foreach (var path in candidates)
            {
                if (File.Exists(path))
                    return File.ReadAllBytes(path);
            }

            foreach (var path in RegularPaths)
            {
                if (File.Exists(path))
                    return File.ReadAllBytes(path);
            }

            return null;
        }

        public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) =>
            new(bold ? "AppFont-Bold" : "AppFont-Regular");
    }
}
