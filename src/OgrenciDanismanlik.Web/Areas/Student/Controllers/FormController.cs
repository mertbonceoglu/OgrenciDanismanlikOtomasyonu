using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Areas.Student.Models;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Infrastructure;
using OgrenciDanismanlik.Web.Infrastructure.Filters;

namespace OgrenciDanismanlik.Web.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = nameof(UserRole.Student))]
[RequireKvkkApproval]
public class FormController(AppDbContext db, IWebHostEnvironment env) : Controller
{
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
            .FirstAsync(s => s.Id == studentId);

        var mother = student.Parents.FirstOrDefault(p => p.ParentType == ParentType.Mother);
        var father = student.Parents.FirstOrDefault(p => p.ParentType == ParentType.Father);

        var model = new StudentFormViewModel
        {
            StudentNumber = student.StudentNumber,
            NationalId = student.NationalId,
            FullName = student.FullName,
            DepartmentName = student.Department.Name,
            EducationType = student.EducationType,
            Gpa = student.Gpa,
            FormCompletedAt = student.FormCompletedAt,

            // Personal
            ExistingPhotoPath = student.PersonalInfo?.PhotoPath,
            BloodType = student.PersonalInfo?.BloodType,
            Phone = student.PersonalInfo?.Phone,
            Email = student.PersonalInfo?.Email,
            BirthPlace = student.PersonalInfo?.BirthPlace,
            BirthDate = student.PersonalInfo?.BirthDate,
            Nationality = student.PersonalInfo?.Nationality,
            HousingType = student.PersonalInfo?.HousingType,
            HousingTypeOther = student.PersonalInfo?.HousingTypeOther,
            Address = student.PersonalInfo?.Address,
            PreviousSchool = student.PersonalInfo?.PreviousSchool,

            // Health
            HasDisability = student.HealthInfo?.HasDisability ?? false,
            DisabilityPercentage = student.HealthInfo?.DisabilityPercentage,
            DisabilityDescription = student.HealthInfo?.DisabilityDescription,
            HasChronicIllness = student.HealthInfo?.HasChronicIllness ?? false,
            ChronicIllnessDescription = student.HealthInfo?.ChronicIllnessDescription,
            IsMartyrOrVeteranChild = student.HealthInfo?.IsMartyrOrVeteranChild ?? false,
            StayedInOrphanage = student.HealthInfo?.StayedInOrphanage ?? false,

            // Mother
            Mother = MapParentToSection(mother),
            Father = MapParentToSection(father),

            // Family & Economy
            ParentsMaritalStatus = student.FamilyInfo?.ParentsMaritalStatus,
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

            HasScholarship = student.FamilyInfo?.HasScholarship ?? false,
            ScholarshipAmount = student.FamilyInfo?.ScholarshipAmount,
            HasStudentLoan = student.FamilyInfo?.HasStudentLoan ?? false,
            StudentLoanAmount = student.FamilyInfo?.StudentLoanAmount,
            IsWorking = student.FamilyInfo?.IsWorking ?? false,
            WorkIncome = student.FamilyInfo?.WorkIncome
        };

        return View(model);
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
            .FirstAsync(s => s.Id == studentId);

        // Upload photo if provided
        if (model.PhotoFile != null && model.PhotoFile.Length > 0)
        {
            var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "photos");
            Directory.CreateDirectory(uploadsDir);
            var extension = Path.GetExtension(model.PhotoFile.FileName);
            var fileName = $"{student.StudentNumber}_{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(uploadsDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await model.PhotoFile.CopyToAsync(stream);
            }
            student.PersonalInfo ??= new StudentPersonalInfo { StudentId = student.Id };
            student.PersonalInfo.PhotoPath = $"/uploads/photos/{fileName}";
        }

        // 1. Personal Info
        student.PersonalInfo ??= new StudentPersonalInfo { StudentId = student.Id };
        student.PersonalInfo.BloodType = model.BloodType;
        student.PersonalInfo.Phone = model.Phone;
        student.PersonalInfo.Email = model.Email;
        student.PersonalInfo.BirthPlace = model.BirthPlace;
        student.PersonalInfo.BirthDate = model.BirthDate;
        student.PersonalInfo.Nationality = model.Nationality;
        student.PersonalInfo.HousingType = model.HousingType;
        student.PersonalInfo.HousingTypeOther = model.HousingTypeOther;
        student.PersonalInfo.Address = model.Address;
        student.PersonalInfo.PreviousSchool = model.PreviousSchool;

        // 2. Health Info
        student.HealthInfo ??= new StudentHealthInfo { StudentId = student.Id };
        student.HealthInfo.HasDisability = model.HasDisability;
        student.HealthInfo.DisabilityPercentage = model.HasDisability ? model.DisabilityPercentage : null;
        student.HealthInfo.DisabilityDescription = model.HasDisability ? model.DisabilityDescription : null;
        student.HealthInfo.HasChronicIllness = model.HasChronicIllness;
        student.HealthInfo.ChronicIllnessDescription = model.HasChronicIllness ? model.ChronicIllnessDescription : null;
        student.HealthInfo.IsMartyrOrVeteranChild = model.IsMartyrOrVeteranChild;
        student.HealthInfo.StayedInOrphanage = model.StayedInOrphanage;

        // 3. Parents
        SaveParent(student, ParentType.Mother, model.Mother);
        SaveParent(student, ParentType.Father, model.Father);

        // 4. Family & Economics
        student.FamilyInfo ??= new StudentFamilyInfo { StudentId = student.Id };
        student.FamilyInfo.ParentsMaritalStatus = model.ParentsMaritalStatus;
        student.FamilyInfo.FamilyAddress = model.FamilyAddress;
        student.FamilyInfo.FamilyPhone = model.FamilyPhone;
        student.FamilyInfo.DisabledFamilyMembers = model.DisabledFamilyMembers;
        student.FamilyInfo.DisabledSiblingNote = model.DisabledSiblingNote;
        student.FamilyInfo.FamilyMonthlyIncome = model.FamilyMonthlyIncome;
        student.FamilyInfo.FamilyHousingType = model.FamilyHousingType;
        student.FamilyInfo.FamilyAssets = model.FamilyAssets;

        student.FamilyInfo.SiblingsInPrimaryOrMiddleSchool = model.SiblingsInPrimaryOrMiddleSchool;
        student.FamilyInfo.SiblingsInHighSchool = model.SiblingsInHighSchool;
        student.FamilyInfo.SiblingsInUniversityInCity = model.SiblingsInUniversityInCity;
        student.FamilyInfo.SiblingsInUniversityOutOfCity = model.SiblingsInUniversityOutOfCity;
        student.FamilyInfo.TotalSiblings = model.TotalSiblings;

        student.FamilyInfo.HasScholarship = model.HasScholarship;
        student.FamilyInfo.ScholarshipAmount = model.HasScholarship ? model.ScholarshipAmount : null;
        student.FamilyInfo.HasStudentLoan = model.HasStudentLoan;
        student.FamilyInfo.StudentLoanAmount = model.HasStudentLoan ? model.StudentLoanAmount : null;
        student.FamilyInfo.IsWorking = model.IsWorking;
        student.FamilyInfo.WorkIncome = model.IsWorking ? model.WorkIncome : null;

        if (submitAction == "complete")
        {
            if (!model.DeclareAccuracy)
            {
                TempData["Error"] = "Formu tamamlamak için bilgilerin doğruluğu beyan kutusunu işaretlemeniz gerekmektedir.";
                return RedirectToAction(nameof(Index));
            }
            student.FormCompletedAt = DateTime.Now;
            TempData["Success"] = "Öğrenci Bilgi Formu (TF-ÖİŞL-13) başarıyla tamamlandı ve danışmanınıza iletildi.";
        }
        else
        {
            TempData["Success"] = "Değişiklikler taslak olarak kaydedildi.";
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private static ParentFormSection MapParentToSection(StudentParent? parent)
    {
        if (parent == null) return new ParentFormSection();
        return new ParentFormSection
        {
            FullName = parent.FullName,
            Phone = parent.Phone,
            Occupation = parent.Occupation,
            HasSocialSecurity = parent.HasSocialSecurity,
            Workplace = parent.Workplace,
            MonthlyIncome = parent.MonthlyIncome,
            EducationLevel = parent.EducationLevel,
            IsAlive = parent.IsAlive,
            DeathYear = parent.DeathYear
        };
    }

    private static void SaveParent(OgrenciDanismanlik.Web.Entities.Student student, ParentType type, ParentFormSection section)
    {
        var parent = student.Parents.FirstOrDefault(p => p.ParentType == type);
        if (parent == null)
        {
            parent = new StudentParent { StudentId = student.Id, ParentType = type };
            student.Parents.Add(parent);
        }

        parent.FullName = section.FullName;
        parent.Phone = section.Phone;
        parent.Occupation = section.Occupation;
        parent.HasSocialSecurity = section.HasSocialSecurity;
        parent.Workplace = section.Workplace;
        parent.MonthlyIncome = section.MonthlyIncome;
        parent.EducationLevel = section.EducationLevel;
        parent.IsAlive = section.IsAlive;
        parent.DeathYear = section.IsAlive ? null : section.DeathYear;
    }
}
