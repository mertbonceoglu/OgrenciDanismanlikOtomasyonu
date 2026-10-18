using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Integrations.Obis;

namespace OgrenciDanismanlik.Web.Services;

/// <summary>
/// OBİS ile yerel veritabanını eşitler. Akış:
///  1) Sistemdeki her aktif danışman için OBİS'ten öğrenci listesi çekilir.
///     - Yeni öğrenci varsa kullanıcı hesabı ile birlikte oluşturulur.
///     - Var olan öğrencinin OBİS bilgileri (ad, bölüm, GANO...) güncellenir.
///     - Danışmanı değiştiyse eski atama kapatılır, yenisi açılır (notlar öğrenciye bağlı olduğu için kaybolmaz).
///  2) Veritabanında aktif olup hiçbir danışmanın listesinde çıkmayan öğrenciler tek tek sorgulanır:
///     - OBİS'te yoksa veya aktif değilse öğrenci pasife alınır (SİLİNMEZ, notlar korunur).
///     - Aktif ama danışmanı sistemde kayıtlı değilse danışman ataması kaldırılır.
/// Hem arka plan servisi (otomatik) hem de yönetici panelindeki "Şimdi Senkronize Et" butonu bu sınıfı kullanır.
/// </summary>
public class ObisSyncService(
    AppDbContext db,
    IObisClient obis,
    IPasswordHasher<User> passwordHasher,
    ILogger<ObisSyncService> logger)
{
    // Otomatik ve elle başlatılan senkronizasyon aynı anda çalışmasın diye.
    private static readonly SemaphoreSlim Lock = new(1, 1);

    /// <summary>Senkronizasyonu çalıştırır. Zaten çalışan bir senkronizasyon varsa null döner.</summary>
    public async Task<ObisSyncLog?> SyncAllAsync(string triggeredBy, CancellationToken ct = default)
    {
        if (!await Lock.WaitAsync(0, ct))
            return null;

        var log = new ObisSyncLog { StartedAt = DateTime.Now, TriggeredBy = triggeredBy };
        try
        {
            await RunAsync(log, ct);
            log.IsSuccess = true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "OBİS senkronizasyonu başarısız oldu.");
            log.IsSuccess = false;
            log.ErrorMessage = ex.Message;
            db.ChangeTracker.Clear(); // Yarım kalan değişiklikleri kaydetme.
        }
        finally
        {
            log.FinishedAt = DateTime.Now;
            db.ObisSyncLogs.Add(log);
            await db.SaveChangesAsync(CancellationToken.None);
            Lock.Release();
        }

        return log;
    }

    private async Task RunAsync(ObisSyncLog log, CancellationToken ct)
    {
        var departments = await db.Units
            .Where(u => u.Type == UnitType.Department && u.Code != null)
            .ToDictionaryAsync(u => u.Code!, ct);

        var advisors = await db.Advisors
            .Where(a => a.User.IsActive)
            .ToListAsync(ct);

        var students = await db.Students
            .Include(s => s.User)
            .ToDictionaryAsync(s => s.StudentNumber, ct);

        var seenStudentNumbers = new HashSet<string>();

        // 1) Danışman listeleri
        foreach (var advisor in advisors)
        {
            var obisStudents = await obis.GetStudentsByAdvisorAsync(advisor.RegistryNumber, ct);
            foreach (var obisStudent in obisStudents)
            {
                seenStudentNumbers.Add(obisStudent.StudentNumber);
                await UpsertStudentAsync(obisStudent, advisor, students, departments, log, ct);
            }
        }

        // 2) Listelerde çıkmayan aktif öğrenciler
        var missingStudents = students.Values
            .Where(s => s.Status == StudentStatus.Active && !seenStudentNumbers.Contains(s.StudentNumber))
            .ToList();

        foreach (var student in missingStudents)
        {
            var obisStudent = await obis.GetStudentAsync(student.StudentNumber, ct);
            if (obisStudent is null || !obisStudent.IsActive)
            {
                await DeactivateAsync(student, obisStudent, ct);
                log.DeactivatedCount++;
            }
            else
            {
                // Öğrenci aktif fakat danışmanı bu sistemde kayıtlı değil.
                await UpsertStudentAsync(obisStudent, null, students, departments, log, ct);
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task UpsertStudentAsync(
        ObisStudent source,
        Advisor? advisor,
        Dictionary<string, Student> students,
        Dictionary<string, Unit> departments,
        ObisSyncLog log,
        CancellationToken ct)
    {
        if (!departments.TryGetValue(source.DepartmentCode, out var department))
        {
            logger.LogWarning("Öğrenci {No} atlandı: '{Code}' kodlu bölüm birim ağacında yok.",
                source.StudentNumber, source.DepartmentCode);
            return;
        }

        if (!students.TryGetValue(source.StudentNumber, out var student))
        {
            student = CreateStudent(source);
            students[source.StudentNumber] = student;
            db.Students.Add(student);
            log.CreatedCount++;
        }
        else
        {
            log.UpdatedCount++;
        }

        // OBİS'ten gelen bilgileri her seferinde güncelle.
        student.FirstName = source.FirstName;
        student.LastName = source.LastName;
        student.NationalId = source.NationalId;
        student.Department = department;
        student.EducationType = (EducationType)source.EducationType;
        student.ClassYear = source.ClassYear;
        student.Gpa = source.Gpa;
        student.Status = StudentStatus.Active;
        student.LastSyncedAt = DateTime.Now;
        student.User.FullName = student.FullName;
        student.User.IsActive = true;

        if (student.CurrentAdvisorId != advisor?.Id)
        {
            var hadAdvisor = student.CurrentAdvisorId is not null;
            await ChangeAdvisorAsync(student, advisor, ct);
            if (hadAdvisor) log.AdvisorChangedCount++;
        }
    }

    private Student CreateStudent(ObisStudent source)
    {
        var user = new User
        {
            UserName = source.StudentNumber,
            FullName = $"{source.FirstName} {source.LastName}",
            Role = UserRole.Student,
            MustChangePassword = true
        };
        // İlk şifre: T.C. kimlik numarası. İlk girişte değiştirilmesi zorunludur.
        user.PasswordHash = passwordHasher.HashPassword(user, source.NationalId);

        return new Student { StudentNumber = source.StudentNumber, User = user };
    }

    /// <summary>Açık danışman atamasını kapatır ve (varsa) yeni danışman için yeni atama açar.</summary>
    private async Task ChangeAdvisorAsync(Student student, Advisor? newAdvisor, CancellationToken ct)
    {
        var now = DateTime.Now;

        if (student.Id != 0)
        {
            var openAssignments = await db.AdvisorAssignments
                .Where(a => a.StudentId == student.Id && a.EndDate == null)
                .ToListAsync(ct);
            foreach (var assignment in openAssignments)
                assignment.EndDate = now;
        }

        student.CurrentAdvisor = newAdvisor;
        student.CurrentAdvisorId = newAdvisor?.Id;

        if (newAdvisor is not null)
            db.AdvisorAssignments.Add(new AdvisorAssignment { Student = student, Advisor = newAdvisor, StartDate = now });
    }

    private async Task DeactivateAsync(Student student, ObisStudent? source, CancellationToken ct)
    {
        student.Status = string.Equals(source?.Status, "Mezun", StringComparison.OrdinalIgnoreCase)
            ? StudentStatus.Graduated
            : StudentStatus.Passive;
        student.LastSyncedAt = DateTime.Now;
        student.User.IsActive = false;
        await ChangeAdvisorAsync(student, null, ct);
    }
}
