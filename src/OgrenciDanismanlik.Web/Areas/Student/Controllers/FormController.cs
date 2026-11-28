using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Student.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Infrastructure.Filters;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = nameof(UserRole.Student))]
[RequireKvkkApproval]
public class FormController(AppDbContext db, IWebHostEnvironment env, StudentFormPdfService pdfService) : Controller
{
    private static readonly string[] AllowedPhotoExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 5 * 1024 * 1024;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var studentId = User.GetStudentId()!.Value;

        var student = await db.Students
            .Include(s => s.Department)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .FirstAsync(s => s.Id == studentId);

        var mother = student.Parents.FirstOrDefault(p => p.ParentType == ParentType.Mother);
        var father = student.Parents.FirstOrDefault(p => p.ParentType == ParentType.Father);

        decimal legacyOtherSum = student.OtherScholarships.Sum(o => o.MonthlyAmount);
        bool receivesOther = (student.FamilyInfo?.ReceivesOtherScholarship ?? false) || legacyOtherSum > 0;
        decimal? otherAmt = student.FamilyInfo?.OtherScholarshipAmount ?? (legacyOtherSum > 0 ? legacyOtherSum : null);

        var model = new StudentFormViewModel
        {
            StudentNumber = student.StudentNumber,
            FullName = student.FullName,
            DepartmentName = student.Department.Name,
            ClassYear = student.ClassYear,
            EducationType = student.EducationType,
            Gpa = student.Gpa,
            CanGraduate = student.CanGraduate,
            FormCompletedAt = student.FormCompletedAt,

            ExistingPhotoPath = student.PersonalInfo?.PhotoPath,
            BloodType = student.PersonalInfo?.BloodType,
            Phone = student.PersonalInfo?.Phone,
            Email = student.PersonalInfo?.Email,
            BirthPlace = student.PersonalInfo?.BirthPlace,
            BirthDate = student.PersonalInfo?.BirthDate,
            HousingType = student.PersonalInfo?.HousingType,
            HousingTypeOther = student.PersonalInfo?.HousingTypeOther,
            Address = student.PersonalInfo?.Address,
            PreviousSchool = student.PersonalInfo?.PreviousSchool,

            HasDisability = student.HealthInfo?.HasDisability ?? false,
            DisabilityPercentage = student.HealthInfo?.DisabilityPercentage,
            DisabilityDescription = student.HealthInfo?.DisabilityDescription,
            HasNonReportedIssue = student.HealthInfo?.HasNonReportedIssue ?? false,
            NonReportedIssueDescription = student.HealthInfo?.NonReportedIssueDescription,
            HasChronicIllness = student.HealthInfo?.HasChronicIllness ?? false,
            ChronicIllnessDescription = student.HealthInfo?.ChronicIllnessDescription,
            IsMartyrOrVeteranChild = student.HealthInfo?.IsMartyrOrVeteranChild ?? false,
            StayedInOrphanage = student.HealthInfo?.StayedInOrphanage ?? false,
            IsDisasterVictim = student.HealthInfo?.IsDisasterVictim ?? false,
            IsNationalAthlete = student.HealthInfo?.IsNationalAthlete ?? false,

            Mother = MapParentToSection(mother),
            Father = MapParentToSection(father),

            ParentsMaritalStatus = student.FamilyInfo?.ParentsMaritalStatus,
            FamilyCity = student.FamilyInfo?.FamilyCity,
            FamilyAddress = student.FamilyInfo?.FamilyAddress,
            FamilyPhone = student.FamilyInfo?.FamilyPhone,
            DisabledFamilyMembers = student.FamilyInfo?.DisabledFamilyMembers ?? DisabledFamilyMembers.None,
            DisabledSiblingNote = student.FamilyInfo?.DisabledSiblingNote,
            FamilyMonthlyIncome = student.FamilyInfo?.FamilyMonthlyIncome,
            FamilyHousingType = student.FamilyInfo?.FamilyHousingType,
            FamilyAssets = student.FamilyInfo?.FamilyAssets ?? FamilyAssets.None,

            SiblingsInPrimaryOrMiddleSchool = student.FamilyInfo?.SiblingsInPrimaryOrMiddleSchool ?? 0,
            SiblingsInHighSchool = student.FamilyInfo?.SiblingsInHighSchool ?? 0,
            SiblingsInUniversityInCity = student.FamilyInfo?.SiblingsInUniversityInCity ?? 0,
            SiblingsInUniversityOutOfCity = student.FamilyInfo?.SiblingsInUniversityOutOfCity ?? 0,
            TotalSiblings = student.FamilyInfo?.TotalSiblings ?? 0,

            ReceivesKykScholarship = student.FamilyInfo?.ReceivesKykScholarship ?? false,
            KykScholarshipAmount = student.FamilyInfo?.KykScholarshipAmount,
            HasStudentLoan = (student.FamilyInfo?.HasStudentLoan ?? false) && !(student.FamilyInfo?.ReceivesKykScholarship ?? false),
            StudentLoanAmount = student.FamilyInfo?.StudentLoanAmount,
            ReceivesOtherScholarship = receivesOther,
            OtherScholarshipAmount = otherAmt,
            WorkType = student.FamilyInfo?.WorkType ?? StudentWorkType.None,
            WorkIncome = student.FamilyInfo?.WorkIncome
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadMyPdf()
    {
        var studentId = User.GetStudentId()!.Value;
        var student = await db.Students
            .Include(s => s.Department).ThenInclude(d => d.Parent)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .FirstAsync(s => s.Id == studentId);

        var pdfBytes = pdfService.GenerateOfficialFormPdf(student);
        return File(pdfBytes, "application/pdf", $"Ogrenci_Bilgi_Formu_{student.StudentNumber}.pdf");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(StudentFormViewModel model, string submitAction)
    {
        var studentId = User.GetStudentId()!.Value;

        var student = await db.Students
            .Include(s => s.Department)
            .Include(s => s.PersonalInfo)
            .Include(s => s.HealthInfo)
            .Include(s => s.FamilyInfo)
            .Include(s => s.Parents)
            .Include(s => s.OtherScholarships)
            .FirstAsync(s => s.Id == studentId);

        // 1) Fotoğraf (Dosyadan veya Webcam Base64)
        var savedPhotoRelPath = await TrySavePhotoAsync(student, model);
        if (savedPhotoRelPath == "INVALID_FORMAT")
        {
            TempData["Error"] = "Sadece JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.";
            return RedirectToAction(nameof(Index));
        }
        if (savedPhotoRelPath == "TOO_LARGE")
        {
            TempData["Error"] = "Fotoğraf boyutu en fazla 5 MB olabilir.";
            return RedirectToAction(nameof(Index));
        }

        student.PersonalInfo ??= new StudentPersonalInfo { StudentId = student.Id };
        if (savedPhotoRelPath is not null)
            student.PersonalInfo.PhotoPath = savedPhotoRelPath;

        student.PersonalInfo.BloodType = model.BloodType;
        student.PersonalInfo.Phone = model.Phone?.Trim();
        student.PersonalInfo.Email = model.Email?.Trim();
        student.PersonalInfo.BirthPlace = model.BirthPlace?.Trim();
        student.PersonalInfo.BirthDate = model.BirthDate;
        student.PersonalInfo.HousingType = model.HousingType;
        student.PersonalInfo.HousingTypeOther = model.HousingType == HousingType.Other ? model.HousingTypeOther?.Trim() : null;
        student.PersonalInfo.Address = model.Address?.Trim();
        student.PersonalInfo.PreviousSchool = model.PreviousSchool?.Trim();

        // 2) Sağlık & Özel Durum
        student.HealthInfo ??= new StudentHealthInfo { StudentId = student.Id };
        student.HealthInfo.HasDisability = model.HasDisability;
        student.HealthInfo.DisabilityPercentage = model.HasDisability ? model.DisabilityPercentage : null;
        student.HealthInfo.DisabilityDescription = model.HasDisability ? model.DisabilityDescription?.Trim() : null;

        student.HealthInfo.HasNonReportedIssue = model.HasNonReportedIssue;
        student.HealthInfo.NonReportedIssueDescription = model.HasNonReportedIssue ? model.NonReportedIssueDescription?.Trim() : null;

        student.HealthInfo.HasChronicIllness = model.HasChronicIllness;
        student.HealthInfo.ChronicIllnessDescription = model.HasChronicIllness ? model.ChronicIllnessDescription?.Trim() : null;
        student.HealthInfo.IsMartyrOrVeteranChild = model.IsMartyrOrVeteranChild;
        student.HealthInfo.StayedInOrphanage = model.StayedInOrphanage;
        student.HealthInfo.IsDisasterVictim = model.IsDisasterVictim;
        student.HealthInfo.IsNationalAthlete = model.IsNationalAthlete;

        // 3) Anne & Baba (çalışma durumu kuralıyla)
        SaveParent(student, ParentType.Mother, model.Mother);
        SaveParent(student, ParentType.Father, model.Father);

        // 4) Aile, Kardeşler & Burslar
        var disabledFlags = model.SelectedDisabledFamilyMembers.Aggregate(
            DisabledFamilyMembers.None, (acc, val) => acc | (DisabledFamilyMembers)val);
        var assetFlags = model.SelectedFamilyAssets.Aggregate(
            FamilyAssets.None, (acc, val) => acc | (FamilyAssets)val);

        student.FamilyInfo ??= new StudentFamilyInfo { StudentId = student.Id };
        student.FamilyInfo.ParentsMaritalStatus = model.ParentsMaritalStatus;
        student.FamilyInfo.FamilyCity = model.FamilyCity?.Trim();
        student.FamilyInfo.FamilyAddress = model.FamilyAddress?.Trim();
        student.FamilyInfo.FamilyPhone = model.FamilyPhone?.Trim();
        student.FamilyInfo.DisabledFamilyMembers = disabledFlags;
        student.FamilyInfo.DisabledSiblingNote = disabledFlags.HasFlag(DisabledFamilyMembers.Sibling)
            ? model.DisabledSiblingNote?.Trim()
            : null;
        student.FamilyInfo.FamilyMonthlyIncome = model.FamilyMonthlyIncome;
        student.FamilyInfo.FamilyHousingType = model.FamilyHousingType;
        student.FamilyInfo.FamilyAssets = assetFlags;

        int pms = Math.Max(0, model.SiblingsInPrimaryOrMiddleSchool);
        int hs = Math.Max(0, model.SiblingsInHighSchool);
        int uin = Math.Max(0, model.SiblingsInUniversityInCity);
        int uout = Math.Max(0, model.SiblingsInUniversityOutOfCity);
        int studyingSum = pms + hs + uin + uout;

        student.FamilyInfo.SiblingsInPrimaryOrMiddleSchool = pms;
        student.FamilyInfo.SiblingsInHighSchool = hs;
        student.FamilyInfo.SiblingsInUniversityInCity = uin;
        student.FamilyInfo.SiblingsInUniversityOutOfCity = uout;
        student.FamilyInfo.TotalSiblings = Math.Max(Math.Max(0, model.TotalSiblings), studyingSum);

        // Eski ayrı kurum listesi varsa temizle; yeni yapıda sadece tutar tutulur
        if (student.OtherScholarships.Any())
            db.StudentScholarships.RemoveRange(student.OtherScholarships);

        // KYK Bursu ve KYK Öğrenim Kredisi aynı anda seçilemez
        bool kykScholarship = model.ReceivesKykScholarship;
        bool kykLoan = !kykScholarship && model.HasStudentLoan;

        student.FamilyInfo.ReceivesKykScholarship = kykScholarship;
        student.FamilyInfo.KykScholarshipAmount = kykScholarship ? model.KykScholarshipAmount : null;
        student.FamilyInfo.HasStudentLoan = kykLoan;
        student.FamilyInfo.StudentLoanAmount = kykLoan ? model.StudentLoanAmount : null;

        student.FamilyInfo.ReceivesOtherScholarship = model.ReceivesOtherScholarship;
        student.FamilyInfo.OtherScholarshipAmount = model.ReceivesOtherScholarship ? model.OtherScholarshipAmount : null;

        student.FamilyInfo.HasScholarship = kykScholarship || model.ReceivesOtherScholarship;
        var totalGrant = (kykScholarship ? model.KykScholarshipAmount ?? 0m : 0m)
            + (model.ReceivesOtherScholarship ? model.OtherScholarshipAmount ?? 0m : 0m);
        student.FamilyInfo.ScholarshipAmount = totalGrant > 0 ? totalGrant : null;

        student.FamilyInfo.WorkType = model.WorkType;
        student.FamilyInfo.IsWorking = model.WorkType != StudentWorkType.None;
        student.FamilyInfo.WorkIncome = model.WorkType != StudentWorkType.None ? model.WorkIncome : null;

        if (submitAction == "complete")
        {
            var missingFields = new List<string>();
            if (string.IsNullOrWhiteSpace(model.Phone)) missingFields.Add("Cep Telefonu");
            if (string.IsNullOrWhiteSpace(model.Email)) missingFields.Add("E-posta Adresi");
            if (!model.BloodType.HasValue) missingFields.Add("Kan Grubu");
            if (!model.BirthDate.HasValue) missingFields.Add("Doğum Tarihi");
            if (!model.HousingType.HasValue) missingFields.Add("Barınma Türü");
            if (string.IsNullOrWhiteSpace(model.Address)) missingFields.Add("İkamet Adresi");

            if (missingFields.Count > 0)
            {
                await db.SaveChangesAsync();
                TempData["Error"] = $"Formunuz taslak olarak kaydedildi ancak tamamlamak için şu zorunlu alanları doldurmalısınız: {string.Join(", ", missingFields)}.";
                return RedirectToAction(nameof(Index));
            }

            if (!model.DeclareAccuracy)
            {
                await db.SaveChangesAsync();
                TempData["Error"] = "Formunuz taslak olarak kaydedildi. Tamamlamak için doğruluk beyan kutusunu işaretlemelisiniz.";
                return RedirectToAction(nameof(Index));
            }

            student.FormCompletedAt = DateTime.Now;
            TempData["Success"] = "Öğrenci Bilgi Formu başarıyla tamamlandı ve danışmanınıza iletildi.";
        }
        else
        {
            TempData["Success"] = "Değişiklikler taslak olarak kaydedildi.";
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> TrySavePhotoAsync(Entities.Student student, StudentFormViewModel model)
    {
        if (model.PhotoFile is not null && model.PhotoFile.Length > 0)
        {
            var extension = Path.GetExtension(model.PhotoFile.FileName).ToLowerInvariant();
            if (!AllowedPhotoExtensions.Contains(extension))
                return "INVALID_FORMAT";
            if (model.PhotoFile.Length > MaxPhotoBytes)
                return "TOO_LARGE";

            var fileName = PreparePhotoPath(student, extension, out var physicalPath);
            await using var stream = new FileStream(physicalPath, FileMode.Create);
            await model.PhotoFile.CopyToAsync(stream);
            return $"uploads/photos/{fileName}";
        }

        if (!string.IsNullOrWhiteSpace(model.WebcamPhotoBase64) && model.WebcamPhotoBase64.Contains("base64,", StringComparison.OrdinalIgnoreCase))
        {
            var base64Part = model.WebcamPhotoBase64.Split("base64,", 2)[1];
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(base64Part);
            }
            catch
            {
                return "INVALID_FORMAT";
            }

            if (bytes.Length == 0)
                return null;
            if (bytes.Length > MaxPhotoBytes)
                return "TOO_LARGE";

            var fileName = PreparePhotoPath(student, ".jpg", out var physicalPath);
            await System.IO.File.WriteAllBytesAsync(physicalPath, bytes);
            return $"uploads/photos/{fileName}";
        }

        return null;
    }

    private string PreparePhotoPath(Entities.Student student, string extension, out string physicalPath)
    {
        var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "photos");
        Directory.CreateDirectory(uploadsDir);

        if (!string.IsNullOrEmpty(student.PersonalInfo?.PhotoPath))
        {
            var oldPhysicalPath = Path.Combine(env.WebRootPath,
                student.PersonalInfo.PhotoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(oldPhysicalPath))
                System.IO.File.Delete(oldPhysicalPath);
        }

        var fileName = $"{student.StudentNumber}_{Guid.NewGuid():N}{extension}";
        physicalPath = Path.Combine(uploadsDir, fileName);
        return fileName;
    }

    private static ParentFormSection MapParentToSection(StudentParent? parent)
    {
        if (parent == null) return new ParentFormSection();
        return new ParentFormSection
        {
            FullName = parent.FullName,
            Phone = parent.Phone,
            EmploymentStatus = parent.EmploymentStatus,
            Occupation = parent.Occupation,
            HasSocialSecurity = parent.HasSocialSecurity,
            Workplace = parent.Workplace,
            MonthlyIncome = parent.MonthlyIncome,
            EducationLevel = parent.EducationLevel,
            IsAlive = parent.IsAlive,
            DeathYear = parent.DeathYear
        };
    }

    private static void SaveParent(Entities.Student student, ParentType type, ParentFormSection section)
    {
        var parent = student.Parents.FirstOrDefault(p => p.ParentType == type);
        if (parent == null)
        {
            parent = new StudentParent { StudentId = student.Id, ParentType = type };
            student.Parents.Add(parent);
        }

        parent.FullName = section.FullName?.Trim();
        parent.IsAlive = section.IsAlive;
        parent.DeathYear = section.IsAlive ? null : section.DeathYear;
        parent.Phone = section.IsAlive ? section.Phone?.Trim() : null;
        parent.EducationLevel = section.EducationLevel;
        parent.HasSocialSecurity = section.HasSocialSecurity;
        parent.MonthlyIncome = section.IsAlive ? section.MonthlyIncome : null;

        parent.EmploymentStatus = section.IsAlive ? section.EmploymentStatus : null;
        if (section.IsAlive && section.EmploymentStatus == ParentEmploymentStatus.Working)
        {
            parent.Occupation = section.Occupation?.Trim();
            parent.Workplace = section.Workplace?.Trim();
        }
        else
        {
            parent.Occupation = null;
            parent.Workplace = null;
        }
    }
}
