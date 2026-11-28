using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.Data;

/// <summary>
/// Uygulama açılışında çalışır:
///  1) Bekleyen migration'ları uygular.
///  2) Selçuk Üniversitesi > Teknoloji Fakültesi (330000) > Bilgisayar Mühendisliği (331100) birim ağacını kurar.
///  3) Bölüm Başkanı (admin) kaydını ve SystemSettings varsayılanlarını oluşturur.
///  4) Bağımsız OBİS Web Servisinden danışman + 100 öğrenciyi çeker ve demo formları/görüşmeleri tohumlar.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await db.Database.MigrateAsync();

        await SeedUnitsAsync(db);
        await SeedAdminAsync(db, config);
        await EnsureCohortDatasetUpgradeAsync(db);
        await NormalizeExistingUserEmailsAsync(db);
        await SeedSystemSettingsAsync(db);

        try
        {
            var syncService = scope.ServiceProvider.GetRequiredService<ObisSyncService>();
            await syncService.SyncAllAsync("Başlangıç Senkronizasyonu");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Başlangıçta bağımsız OBİS web servisine ulaşılamadı; servis açıldığında otomatik senkronize edilecektir.");
        }

        if (config.GetValue<bool>("Seed:DemoData"))
        {
            await SeedArchivedSampleStudentsAsync(db);
            await SeedDemoStudentFormsAndMeetingsAsync(db);
            await SeedDemoAnnouncementsAsync(db);
        }
    }

    private static async Task SeedUnitsAsync(AppDbContext db)
    {
        var university = await db.Units.FirstOrDefaultAsync(u => u.Type == UnitType.University);
        if (university is null)
        {
            university = new Unit { Name = "Selçuk Üniversitesi", Type = UnitType.University, IsActive = true };
            var faculty = new Unit { Name = "Teknoloji Fakültesi", Code = "330000", Type = UnitType.Faculty, Parent = university, IsActive = true };
            var ceng = new Unit { Name = "Bilgisayar Mühendisliği", Code = "331100", Type = UnitType.Department, Parent = faculty, IsActive = true };

            db.Units.AddRange(university, faculty, ceng);
            await db.SaveChangesAsync();
            return;
        }

        if (university.Name == "Üniversite")
            university.Name = "Selçuk Üniversitesi";

        var fac = await db.Units.FirstOrDefaultAsync(u => u.Type == UnitType.Faculty && u.ParentId == university.Id);
        if (fac is not null && fac.Code == "TEK")
            fac.Code = "330000";

        // Eski "BLM" kodlu bölüm varsa 6 haneli "331100" koduna güncelle
        var blm = await db.Units.FirstOrDefaultAsync(u => u.Type == UnitType.Department && (u.Code == "BLM" || u.Code == "331100"));
        if (blm is not null)
        {
            blm.Code = "331100";
            blm.IsActive = true;
        }
        else if (fac is not null)
        {
            blm = new Unit { Name = "Bilgisayar Mühendisliği", Code = "331100", Type = UnitType.Department, ParentId = fac.Id, IsActive = true };
            db.Units.Add(blm);
        }

        await db.SaveChangesAsync();

        // Diğer eski demo bölümleri pasifleştir (yalnızca aktif bölüm 331100 odağında kalsın)
        var otherDepts = await db.Units.Where(u => u.Type == UnitType.Department && u.Code != "331100" && u.IsActive).ToListAsync();
        foreach (var d in otherDepts)
            d.IsActive = false;

        await db.SaveChangesAsync();
    }

    private static async Task SeedAdminAsync(AppDbContext db, IConfiguration config)
    {
        var headEmail = (config["Seed:DepartmentHeadEmail"] ?? "kemal.ozkan@selcuk.edu.tr").Trim().ToLowerInvariant();
        var headName = config["Seed:DepartmentHeadFullName"] ?? "Prof. Dr. Kemal Özkan";

        var existing = await db.Users.FirstOrDefaultAsync(u =>
            u.Role == UserRole.Admin || u.Email == headEmail || u.UserName == headEmail || u.UserName == "admin");
        if (existing is not null)
        {
            existing.UserName = headEmail;
            existing.Email = headEmail;
            existing.FullName = headName;
            existing.Role = UserRole.Admin;
            existing.IsActive = true;
            await db.SaveChangesAsync();
            return;
        }

        db.Users.Add(new User
        {
            UserName = headEmail,
            Email = headEmail,
            FullName = headName,
            Role = UserRole.Admin,
            IsActive = true
        });
        await db.SaveChangesAsync();
    }

    private static async Task NormalizeExistingUserEmailsAsync(AppDbContext db)
    {
        var advisors = await db.Advisors.Include(a => a.User).ToListAsync();
        foreach (var adv in advisors)
        {
            var email = (!string.IsNullOrWhiteSpace(adv.User.Email) ? adv.User.Email : $"{adv.RegistryNumber}@selcuk.edu.tr")
                .Trim().ToLowerInvariant();
            if (adv.User.UserName != email || adv.User.Email != email)
            {
                adv.User.UserName = email;
                adv.User.Email = email;
            }
        }

        var students = await db.Students.Include(s => s.User).ToListAsync();
        foreach (var st in students)
        {
            var email = $"{st.StudentNumber.Trim()}@ogr.selcuk.edu.tr".ToLowerInvariant();
            if (st.User.UserName != email || st.User.Email != email)
            {
                st.User.UserName = email;
                st.User.Email = email;
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedSystemSettingsAsync(AppDbContext db)
    {
        if (await db.SystemSettings.AnyAsync())
            return;

        db.SystemSettings.Add(new SystemSetting());
        await db.SaveChangesAsync();
    }

    private static async Task EnsureCohortDatasetUpgradeAsync(AppDbContext db)
    {
        var advisorCount = await db.Advisors.CountAsync();
        var activeCount = await db.Students.CountAsync(s => s.Status == StudentStatus.Active);
        if (advisorCount == 10 && activeCount == 600)
            return;

        db.AdvisorAnnouncements.RemoveRange(await db.AdvisorAnnouncements.ToListAsync());
        db.AdvisorNotes.RemoveRange(await db.AdvisorNotes.ToListAsync());
        db.AdvisorAssignments.RemoveRange(await db.AdvisorAssignments.ToListAsync());
        await db.SaveChangesAsync();

        db.Students.RemoveRange(await db.Students.ToListAsync());
        await db.SaveChangesAsync();

        db.Advisors.RemoveRange(await db.Advisors.ToListAsync());
        await db.SaveChangesAsync();

        db.Users.RemoveRange(await db.Users.Where(u => u.Role != UserRole.Admin).ToListAsync());
        await db.SaveChangesAsync();
    }

    private static async Task SeedArchivedSampleStudentsAsync(AppDbContext db)
    {
        if (await db.Students.AnyAsync(s => s.Status != StudentStatus.Active))
            return;

        var dept = await db.Units.FirstOrDefaultAsync(u => u.Type == UnitType.Department && u.IsActive);
        if (dept is null)
            return;

        (string No, string First, string Last, StudentStatus Status, decimal Gpa)[] samples =
        [
            ("213310901", "Emirhan", "Yıldırım", StudentStatus.Graduated, 3.12m),
            ("213310902", "Sümeyye", "Aktaş", StudentStatus.Graduated, 3.45m),
            ("213310903", "Furkan", "Karahan", StudentStatus.Graduated, 2.78m),
            ("213310904", "Esra", "Özer", StudentStatus.Graduated, 3.60m),
            ("213310905", "Mert", "Güler", StudentStatus.Graduated, 2.41m),
            ("213310906", "Kadir", "Toprak", StudentStatus.Passive, 1.85m),
            ("213310907", "Tuğba", "Demirci", StudentStatus.Passive, 2.10m),
            ("213310908", "Yasin", "Polat", StudentStatus.Passive, 1.92m)
        ];

        foreach (var item in samples)
        {
            var email = $"{item.No}@ogr.selcuk.edu.tr";
            var user = new User
            {
                UserName = email,
                Email = email,
                FullName = $"{item.First} {item.Last}",
                Role = UserRole.Student,
                IsActive = false
            };

            db.Students.Add(new Student
            {
                StudentNumber = item.No,
                FirstName = item.First,
                LastName = item.Last,
                DepartmentId = dept.Id,
                EducationType = EducationType.Normal,
                ClassYear = 4,
                Gpa = item.Gpa,
                CanGraduate = false,
                Status = item.Status,
                User = user,
                LastSyncedAt = DateTime.Now
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoStudentFormsAndMeetingsAsync(AppDbContext db)
    {
        if (await db.StudentPersonalInfos.CountAsync() >= 100)
            return;

        var activeStudents = await db.Students
            .Include(s => s.PersonalInfo)
            .Include(s => s.CurrentAdvisor).ThenInclude(a => a!.User)
            .Where(s => s.Status == StudentStatus.Active && s.CurrentAdvisorId != null)
            .OrderBy(s => s.CurrentAdvisor!.RegistryNumber)
            .ThenBy(s => s.StudentNumber)
            .ToListAsync();

        if (!activeStudents.Any())
            return;

        var students = new List<Student>();
        var noteStudentIds = new HashSet<int>();
        int advIdx = 0;

        foreach (var group in activeStudents.GroupBy(s => s.CurrentAdvisorId!.Value))
        {
            int takeCount = 34 + (advIdx % 5); // Her danışmanda 34-38 form onaylı öğrenci
            var picked = group.Take(takeCount).ToList();
            students.AddRange(picked);

            foreach (var noteStudent in picked.Take(3))
                noteStudentIds.Add(noteStudent.Id);

            advIdx++;
        }

        string[] cities = ["Ankara", "Konya", "İstanbul", "İzmir", "Antalya", "Kayseri", "Bursa", "Eskişehir", "Samsun", "Adana"];
        BloodType[] bloods = [BloodType.APositive, BloodType.ABPositive, BloodType.ZeroPositive, BloodType.BPositive, BloodType.ANegative, BloodType.ZeroNegative, BloodType.ABNegative];
        string[] schools = ["Konya Meram Fen Lisesi", "Ankara Atatürk Anadolu Lisesi", "İzmir Fen Lisesi", "Kayseri Nuh Mehmet Küçükçalık Anadolu Lisesi", "Antalya Anadolu Lisesi"];

        for (int i = 0; i < students.Count; i++)
        {
            var s = students[i];
            if (s.PersonalInfo is not null)
                continue;
            var city = cities[i % cities.Length];
            var blood = bloods[i % bloods.Length];
            var birthPlace = cities[(i + 2) % cities.Length];
            var housing = (i % 4) switch
            {
                0 => HousingType.KykDormitory,
                1 => HousingType.StudentHouseRent,
                2 => HousingType.Home,
                _ => HousingType.PrivateDormitory
            };

            s.PersonalInfo = new StudentPersonalInfo
            {
                BloodType = blood,
                Phone = $"053{(i % 9) + 1} {(100 + i):000} {(10 + i):00} {(20 + i):00}",
                Email = $"{s.StudentNumber}@ogr.selcuk.edu.tr",
                BirthPlace = birthPlace,
                BirthDate = new DateOnly(2007 - s.ClassYear, ((i % 11) + 1), ((i % 25) + 1)),
                HousingType = housing,
                Address = housing == HousingType.KykDormitory
                    ? "Selçuklu / Bosna Hersek Mah. KYK Alaaddin Keykubat Yurdu"
                    : housing == HousingType.Home
                        ? $"{city} Merkez / Aile İkameti"
                        : "Bosna Hersek Mah. Osmanlı Cad. No:14 Selçuklu / Konya",
                PreviousSchool = schools[i % schools.Length]
            };

            bool officialDisabled = i is 2 or 14 or 22;
            bool nonReportedIssue = i is 0 or 5 or 11 or 19;
            bool martyrChild = i is 3 or 17;
            bool orphanage = i is 7;
            bool chronic = i is 4 or 16;

            s.HealthInfo = new StudentHealthInfo
            {
                HasDisability = officialDisabled,
                DisabilityPercentage = officialDisabled ? (i == 2 ? 45 : 60) : null,
                DisabilityDescription = officialDisabled ? "Ortopedik / Görme Engeli" : null,
                HasNonReportedIssue = nonReportedIssue,
                NonReportedIssueDescription = nonReportedIssue
                    ? (i % 2 == 0 ? "Uzaktan tahtayı göremiyorum, ön sıralarda oturmam gerekiyor." : "Sağ kulakta hafif işitme güçlüğü mevcut.")
                    : null,
                HasChronicIllness = chronic,
                ChronicIllnessDescription = chronic ? "Astım / Düzenli ilaç takibi" : null,
                IsMartyrOrVeteranChild = martyrChild,
                StayedInOrphanage = orphanage,
                IsDisasterVictim = i == 9
            };

            bool fatherDead = i is 1 or 7 or 13;
            bool motherDead = i is 7 or 21;
            bool divorced = !fatherDead && !motherDead && (i is 6 or 18);

            decimal fatherIncome = fatherDead ? 0m : (i % 3 == 0 ? 18500m : i % 3 == 1 ? 26000m : 42000m);
            decimal motherIncome = motherDead ? 0m : (i % 2 == 0 ? 0m : 22104m);
            decimal familyIncome = fatherIncome + motherIncome;

            s.Parents.Add(new StudentParent
            {
                ParentType = ParentType.Mother,
                FullName = $"Ayşe {s.LastName}",
                Phone = motherDead ? null : $"0542 {(200 + i):000} 11 22",
                EmploymentStatus = motherDead ? null : (motherIncome > 0 ? ParentEmploymentStatus.Working : ParentEmploymentStatus.NotWorking),
                Occupation = (!motherDead && motherIncome > 0) ? "Kamu Çalışanı" : null,
                Workplace = (!motherDead && motherIncome > 0) ? "İl Milli Eğitim Müdürlüğü" : null,
                HasSocialSecurity = !motherDead && motherIncome > 0,
                MonthlyIncome = motherDead ? null : motherIncome,
                EducationLevel = EducationLevel.HighSchool,
                IsAlive = !motherDead,
                DeathYear = motherDead ? 2021 : null
            });

            s.Parents.Add(new StudentParent
            {
                ParentType = ParentType.Father,
                FullName = $"Mustafa {s.LastName}",
                Phone = fatherDead ? null : $"0533 {(300 + i):000} 33 44",
                EmploymentStatus = fatherDead ? null : (fatherIncome <= 20000m ? ParentEmploymentStatus.Retired : ParentEmploymentStatus.Working),
                Occupation = (!fatherDead && fatherIncome > 20000m) ? "Mühendis / Memur" : null,
                Workplace = (!fatherDead && fatherIncome > 20000m) ? "Özel Sektör" : null,
                HasSocialSecurity = !fatherDead,
                MonthlyIncome = fatherDead ? null : fatherIncome,
                EducationLevel = EducationLevel.HighSchool,
                IsAlive = !fatherDead,
                DeathYear = fatherDead ? 2019 : null
            });

            bool kykGrant = i % 5 == 1;
            bool kykLoan = !kykGrant && (i % 3 == 0);
            bool hasOtherGrant = i % 4 == 0;
            decimal? otherGrantAmount = hasOtherGrant ? (i % 8 == 0 ? 4500m : 2000m) : null;

            var familyInfo = new StudentFamilyInfo
            {
                ParentsMaritalStatus = divorced ? ParentsMaritalStatus.Divorced : ParentsMaritalStatus.Together,
                FamilyCity = city,
                FamilyAddress = $"{city} Merkez Mahallesi Cumhuriyet Cad. No:{10 + i}",
                FamilyPhone = $"0332 {(400 + i):000} 45 67",
                DisabledFamilyMembers = i == 8 ? DisabledFamilyMembers.Mother : DisabledFamilyMembers.None,
                FamilyMonthlyIncome = familyIncome,
                FamilyHousingType = (i % 2 == 0) ? FamilyHousingType.Rent : FamilyHousingType.OwnHouse,
                FamilyAssets = (i % 5 == 0) ? FamilyAssets.Car : FamilyAssets.None,
                SiblingsInPrimaryOrMiddleSchool = i % 3 == 0 ? 1 : 0,
                SiblingsInHighSchool = i % 2 == 0 ? 1 : 0,
                SiblingsInUniversityInCity = i % 6 == 0 ? 1 : 0,
                SiblingsInUniversityOutOfCity = i % 4 == 1 ? 1 : 0,
                TotalSiblings = (i % 3) + 1,
                ReceivesKykScholarship = kykGrant,
                KykScholarshipAmount = kykGrant ? 3000m : null,
                ReceivesOtherScholarship = hasOtherGrant,
                OtherScholarshipAmount = otherGrantAmount,
                HasStudentLoan = kykLoan,
                StudentLoanAmount = kykLoan ? 3000m : null,
                WorkType = i == 15 ? StudentWorkType.PartTime : StudentWorkType.None,
                IsWorking = i == 15,
                WorkIncome = i == 15 ? 8500m : null
            };

            familyInfo.HasScholarship = kykGrant || hasOtherGrant;
            var totalGrant = (kykGrant ? 3000m : 0m) + (otherGrantAmount ?? 0m);
            familyInfo.ScholarshipAmount = totalGrant > 0 ? totalGrant : null;

            s.FamilyInfo = familyInfo;
            s.KvkkApprovedAt = DateTime.Now.AddDays(-5);
            s.KvkkVersion = "1.0";
            s.FormCompletedAt = DateTime.Now.AddDays(-2);

            if (s.CurrentAdvisor is not null && noteStudentIds.Contains(s.Id))
            {
                s.Notes.Add(new AdvisorNote
                {
                    AuthorId = s.CurrentAdvisor.Id,
                    AuthorName = s.CurrentAdvisor.DisplayName,
                    Category = i % 2 == 0 ? AdvisorNoteCategory.Scholarship : AdvisorNoteCategory.Academic,
                    Subject = i % 2 == 0 ? "Yemek Bursu ve Sosyal Destek Görüşmesi" : "Ders Seçimi ve Akademik Takip",
                    Content = i % 2 == 0
                        ? "Öğrenci aile gelir durumu ve barınma şartları hakkında bilgi verdi. Yemek bursu başvurusu için yönlendirildi."
                        : "Dönem ders programı ve GANO hedefi üzerine planlama yapıldı.",
                    MeetingDate = DateTime.Now.AddDays(-((i % 14) + 1))
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoAnnouncementsAsync(AppDbContext db)
    {
        if (await db.AdvisorAnnouncements.AnyAsync())
            return;

        var firstAdvisor = await db.Advisors.FirstOrDefaultAsync(a => a.RegistryNumber == "10001");
        if (firstAdvisor is null)
            return;

        db.AdvisorAnnouncements.Add(new AdvisorAnnouncement
        {
            AdvisorId = firstAdvisor.Id,
            TargetStudentId = null,
            Title = "Öğrenci Bilgi Formu Güncellemesi Hakkında",
            Content = "2026-2027 Güz Dönemi danışmanlık işlemleri kapsamında Öğrenci Bilgi Formunu eksiksiz doldurup onaylamanız gerekmektedir.",
            IsActive = true
        });

        await db.SaveChangesAsync();
    }
}
