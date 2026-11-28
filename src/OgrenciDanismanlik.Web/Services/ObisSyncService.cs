using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;
using OgrenciDanismanlik.Web.Integrations.Obis;

namespace OgrenciDanismanlik.Web.Services;

/// <summary>
/// Bağımsız Okul/OBİS Web Servisleri ile yerel veritabanını eşitler:
///  1) 2. Web Servisi (6 haneli bölüm kodu) ile bölümdeki danışmanlar çekilir.
///  2) 1. Web Servisi (4-5 haneli sicil no) ile her danışmanın öğrencileri çekilir.
///  3) Listelerde çıkmayan aktif öğrenciler tekil sorguyla kontrol edilir; mezun/pasif olanlar arşive alınır.
/// </summary>
public class ObisSyncService(
    AppDbContext db,
    IObisClient obis,
    IOptions<ObisOptions> obisOptions,
    ILogger<ObisSyncService> logger)
{
    private static readonly SemaphoreSlim Lock = new(1, 1);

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
            logger.LogError(ex, "OBİS web servisi senkronizasyonu başarısız oldu.");
            log.IsSuccess = false;
            log.ErrorMessage = ex.Message;
            db.ChangeTracker.Clear();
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

    public async Task<bool> SyncSingleStudentAsync(string studentNumber, CancellationToken ct = default)
    {
        var source = await obis.GetStudentAsync(studentNumber, ct);
        if (source is null)
            return false;

        var department = await db.Units.FirstOrDefaultAsync(u => u.Type == UnitType.Department && u.Code == source.DepartmentCode, ct);
        if (department is null)
            return false;

        Advisor? advisor = null;
        if (!string.IsNullOrWhiteSpace(source.AdvisorRegistryNumber))
        {
            advisor = await db.Advisors
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.RegistryNumber == source.AdvisorRegistryNumber, ct);
        }

        var students = await db.Students
            .Include(s => s.User)
            .Where(s => s.StudentNumber == studentNumber)
            .ToDictionaryAsync(s => s.StudentNumber, ct);

        var departments = new Dictionary<string, Unit> { [department.Code!] = department };
        await UpsertStudentAsync(source, advisor, students, departments, new ObisSyncLog(), ct);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task RunAsync(ObisSyncLog log, CancellationToken ct)
    {
        var departments = await db.Units
            .Where(u => u.Type == UnitType.Department && u.Code != null && u.IsActive)
            .ToDictionaryAsync(u => u.Code!, ct);

        // 1) Bölüm kodlarına göre 2. Web Servisinden danışmanları çek
        var existingAdvisors = await db.Advisors
            .Include(a => a.User)
            .ToDictionaryAsync(a => a.RegistryNumber, ct);

        var seenAdvisorRegistries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deptCodes = obisOptions.Value.DepartmentCodes.Length > 0
            ? obisOptions.Value.DepartmentCodes
            : [.. departments.Keys];

        foreach (var deptCode in deptCodes)
        {
            if (!departments.TryGetValue(deptCode, out var dept))
                continue;

            var obisAdvisors = await obis.GetAdvisorsByDepartmentAsync(deptCode, ct);
            foreach (var srcAdv in obisAdvisors)
            {
                seenAdvisorRegistries.Add(srcAdv.RegistryNumber);
                var advEmail = (!string.IsNullOrWhiteSpace(srcAdv.Email)
                    ? srcAdv.Email
                    : $"{srcAdv.RegistryNumber}@selcuk.edu.tr").Trim().ToLowerInvariant();

                if (!existingAdvisors.TryGetValue(srcAdv.RegistryNumber, out var adv))
                {
                    var advUser = await db.Users.FirstOrDefaultAsync(
                        u => u.Email == advEmail || u.UserName == advEmail || u.UserName == srcAdv.RegistryNumber, ct);
                    if (advUser is null)
                    {
                        advUser = new User
                        {
                            UserName = advEmail,
                            FullName = srcAdv.FullName,
                            Email = advEmail,
                            Role = UserRole.Advisor,
                            IsActive = srcAdv.IsActive
                        };
                    }
                    else
                    {
                        // Mevcut kullanıcının uygulama içi rolü (ör. Admin) OBİS eşitlemesiyle ezilmez.
                        advUser.UserName = advEmail;
                        advUser.Email = advEmail;
                        advUser.FullName = srcAdv.FullName;
                        advUser.IsActive = srcAdv.IsActive;
                    }

                    adv = new Advisor
                    {
                        User = advUser,
                        RegistryNumber = srcAdv.RegistryNumber,
                        Title = srcAdv.Title,
                        Department = dept
                    };
                    existingAdvisors[srcAdv.RegistryNumber] = adv;
                    db.Advisors.Add(adv);
                }
                else
                {
                    adv.Title = srcAdv.Title;
                    adv.Department = dept;
                    adv.User.UserName = advEmail;
                    adv.User.FullName = srcAdv.FullName;
                    adv.User.Email = advEmail;
                    adv.User.IsActive = srcAdv.IsActive;
                }
            }
        }

        await db.SaveChangesAsync(ct);

        var activeAdvisors = existingAdvisors.Values
            .Where(a => a.User.IsActive && seenAdvisorRegistries.Contains(a.RegistryNumber))
            .ToList();

        var students = await db.Students
            .Include(s => s.User)
            .ToDictionaryAsync(s => s.StudentNumber, ct);

        var seenStudentNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 2) Her danışmanın sicil numarasıyla 1. Web Servisinden öğrencilerini çek
        foreach (var advisor in activeAdvisors)
        {
            var obisStudents = await obis.GetStudentsByAdvisorAsync(advisor.RegistryNumber, ct);
            foreach (var obisStudent in obisStudents)
            {
                seenStudentNumbers.Add(obisStudent.StudentNumber);
                await UpsertStudentAsync(obisStudent, advisor, students, departments, log, ct);
            }
        }

        // 3) Listelerde çıkmayan aktif öğrenciler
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

        var (firstName, lastName) = source.SplitName();
        var studentEmail = $"{source.StudentNumber.Trim()}@ogr.selcuk.edu.tr".ToLowerInvariant();

        if (!students.TryGetValue(source.StudentNumber, out var student))
        {
            var user = new User
            {
                UserName = studentEmail,
                Email = studentEmail,
                FullName = source.FullName,
                Role = UserRole.Student,
                IsActive = source.IsActive
            };
            student = new Student
            {
                StudentNumber = source.StudentNumber,
                User = user
            };
            students[source.StudentNumber] = student;
            db.Students.Add(student);
            log.CreatedCount++;
        }
        else
        {
            log.UpdatedCount++;
        }

        student.FirstName = firstName;
        student.LastName = lastName;
        student.Department = department;
        student.EducationType = (EducationType)source.EducationType;
        student.ClassYear = source.ClassYear;
        student.Gpa = source.Gpa;
        student.CanGraduate = source.CanGraduate || string.Equals(source.AcademicStatus, "Mezun Olabilir", StringComparison.OrdinalIgnoreCase);
        student.Status = ParseStatus(source.AcademicStatus);
        student.LastSyncedAt = DateTime.Now;
        student.User.UserName = studentEmail;
        student.User.Email = studentEmail;
        student.User.FullName = source.FullName;
        student.User.IsActive = student.Status == StudentStatus.Active;

        var targetAdvisor = student.Status == StudentStatus.Active ? advisor : null;
        if (student.CurrentAdvisorId != targetAdvisor?.Id)
        {
            var hadAdvisor = student.CurrentAdvisorId is not null;
            await ChangeAdvisorAsync(student, targetAdvisor, ct);
            if (hadAdvisor && targetAdvisor is not null) log.AdvisorChangedCount++;
        }
    }

    private static StudentStatus ParseStatus(string? academicStatus)
    {
        if (string.Equals(academicStatus, "Mezun", StringComparison.OrdinalIgnoreCase))
            return StudentStatus.Graduated;
        if (string.Equals(academicStatus, "Pasif", StringComparison.OrdinalIgnoreCase))
            return StudentStatus.Passive;
        return StudentStatus.Active;
    }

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
        student.Status = string.Equals(source?.AcademicStatus, "Mezun", StringComparison.OrdinalIgnoreCase)
            ? StudentStatus.Graduated
            : StudentStatus.Passive;
        student.CanGraduate = false;
        student.LastSyncedAt = DateTime.Now;
        student.User.IsActive = false;
        await ChangeAdvisorAsync(student, null, ct);
    }
}
