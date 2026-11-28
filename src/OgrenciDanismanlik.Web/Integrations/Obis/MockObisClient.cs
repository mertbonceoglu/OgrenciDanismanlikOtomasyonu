namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>
/// Harici OBİS/SSO web servisi kapalı olduğunda otomatik devreye giren
/// (ve UseMock=true modunda birincil çalışan) deterministik bellek içi yedek istemci.
/// 10 danışman × 60 aktif öğrenci (toplam 600) kohort/sınıf tutarlılığıyla üretir.
/// </summary>
public class MockObisClient : IObisClient
{
    public const string FacultyName = "Teknoloji Fakültesi";
    public const string DepartmentCode = "331100";
    public const string DepartmentName = "Bilgisayar Mühendisliği";
    public const string DepartmentHeadEmail = "kemal.ozkan@selcuk.edu.tr";

    private sealed record AdvisorSeedSpec(
        string RegistryNumber,
        string Title,
        string FullName,
        string Email,
        int PrimaryClass,
        int EducationType,
        int ExceptionCount,
        int ExceptionClass);

    private static readonly AdvisorSeedSpec[] AdvisorSpecs =
    [
        new("10001", "Dr. Öğr. Üyesi", "Ali Yılmaz", "ali.yilmaz@selcuk.edu.tr", 1, 1, 0, 1),
        new("10002", "Doç. Dr.", "Fatma Kılıç", "fatma.kilic@selcuk.edu.tr", 1, 1, 0, 1),
        new("10003", "Dr. Öğr. Üyesi", "Murat Demir", "murat.demir@selcuk.edu.tr", 1, 1, 1, 2),
        new("10004", "Doç. Dr.", "Zeynep Aydın", "zeynep.aydin@selcuk.edu.tr", 2, 1, 1, 1),
        new("10005", "Dr. Öğr. Üyesi", "Emre Çelik", "emre.celik@selcuk.edu.tr", 2, 1, 0, 2),
        new("10006", "Prof. Dr.", "Hasan Ekinci", "hasan.ekinci@selcuk.edu.tr", 3, 1, 2, 2),
        new("10007", "Doç. Dr.", "Selin Kaya", "selin.kaya@selcuk.edu.tr", 3, 2, 0, 3),
        new("10008", "Prof. Dr.", "Gökhan Arslan", "gokhan.arslan@selcuk.edu.tr", 4, 1, 0, 4),
        new("10009", "Doç. Dr.", "Elif Koç", "elif.koc@selcuk.edu.tr", 4, 1, 1, 3),
        new("10010", "Dr. Öğr. Üyesi", "Burak Şahin", "burak.sahin@selcuk.edu.tr", 4, 2, 0, 4)
    ];

    private readonly List<ObisAdvisor> _advisors;
    private readonly List<ObisStudent> _students;

    public MockObisClient()
    {
        _advisors = BuildAdvisors();
        _students = BuildStudents();
    }

    public Task<IReadOnlyList<ObisStudent>> GetStudentsByAdvisorAsync(string registryNumber, CancellationToken ct = default)
    {
        var list = _students
            .Where(s => string.Equals(s.AdvisorRegistryNumber, registryNumber.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.StudentNumber)
            .ToList();
        return Task.FromResult<IReadOnlyList<ObisStudent>>(list);
    }

    public Task<IReadOnlyList<ObisAdvisor>> GetAdvisorsByDepartmentAsync(string departmentCode, CancellationToken ct = default)
    {
        var list = _advisors
            .Where(a => string.Equals(a.DepartmentCode, departmentCode.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.RegistryNumber)
            .ToList();
        return Task.FromResult<IReadOnlyList<ObisAdvisor>>(list);
    }

    public Task<ObisStudent?> GetStudentAsync(string studentNumber, CancellationToken ct = default)
    {
        var student = _students.FirstOrDefault(
            s => string.Equals(s.StudentNumber, studentNumber.Trim(), StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(student);
    }

    public Task<ObisAuthResult> VerifyCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return Task.FromResult(new ObisAuthResult { IsAuthenticated = false });

        var normalized = email.Trim().ToLowerInvariant();

        if (normalized == DepartmentHeadEmail && password == "Admin123!")
            return Task.FromResult(new ObisAuthResult { IsAuthenticated = true });

        if (AdvisorSpecs.Any(a => string.Equals(a.Email, normalized, StringComparison.OrdinalIgnoreCase)) && password == "Danisman123!")
            return Task.FromResult(new ObisAuthResult { IsAuthenticated = true });

        if (normalized.EndsWith("@ogr.selcuk.edu.tr", StringComparison.OrdinalIgnoreCase) && password == "Ogrenci123!")
            return Task.FromResult(new ObisAuthResult { IsAuthenticated = true });

        return Task.FromResult(new ObisAuthResult { IsAuthenticated = false });
    }

    public Task<ObisAcademicCalendar?> GetAcademicCalendarAsync(CancellationToken ct = default) =>
        Task.FromResult<ObisAcademicCalendar?>(new ObisAcademicCalendar());

    private static List<ObisAdvisor> BuildAdvisors() =>
        AdvisorSpecs.Select(spec => new ObisAdvisor
        {
            RegistryNumber = spec.RegistryNumber,
            Title = spec.Title,
            FullName = spec.FullName,
            Email = spec.Email,
            DepartmentCode = DepartmentCode,
            IsActive = true
        }).ToList();

    private static List<ObisStudent> BuildStudents()
    {
        string[] firstNames =
        [
            "Ahmet", "Mehmet", "Zeynep", "Ayşe", "Burak", "Selin", "Emre", "Deniz", "Can", "Merve",
            "Oğuz", "Kerem", "Ece", "Yusuf", "Büşra", "Furkan", "Seda", "Taha", "İrem", "Kaan",
            "Buse", "Enes", "Gökhan", "Ceren", "Batuhan", "Melike", "Alper", "Beyza", "Onur", "Dilara",
            "Hakan", "Nisa", "Arda", "Şeyma", "Berkay", "Ezgi", "Umut", "Sıla", "Talha", "Rabia"
        ];

        string[] lastNames =
        [
            "Kaya", "Demir", "Çelik", "Şahin", "Öztürk", "Aydın", "Arslan", "Koç", "Kurt", "Özdemir",
            "Polat", "Aksoy", "Erdoğan", "Doğan", "Yalçın", "Çetin", "Güneş", "Korkmaz", "Yücel", "Acar",
            "Kara", "Şimşek", "Aslan", "Taş", "Aktaş", "Bulut", "Sarı", "Kaplan", "Turan", "Avcı"
        ];

        var list = new List<ObisStudent>(AdvisorSpecs.Length * 60);

        for (int advisorIndex = 0; advisorIndex < AdvisorSpecs.Length; advisorIndex++)
        {
            var spec = AdvisorSpecs[advisorIndex];
            for (int j = 0; j < 60; j++)
            {
                if (advisorIndex == 0 && j == 0)
                {
                    list.Add(CreateStudent("250101001", spec.RegistryNumber, "Elif Yıldız", 1, null, "Aktif", false, 1));
                    continue;
                }

                int globalIndex = advisorIndex * 60 + j;
                bool isException = j >= 60 - spec.ExceptionCount;
                int classYear = isException ? spec.ExceptionClass : spec.PrimaryClass;

                int entryYearPrefix = isException && spec.ExceptionClass < spec.PrimaryClass
                    ? 26 - spec.PrimaryClass
                    : (classYear == 4 && j >= 56 ? 21 : 26 - classYear);

                string studentNumber = $"{entryYearPrefix}331{1001 + globalIndex:0000}";

                var firstName = firstNames[(globalIndex * 7 + j * 3) % firstNames.Length];
                var lastName = lastNames[(globalIndex * 11 + advisorIndex * 5) % lastNames.Length];
                var fullName = $"{firstName} {lastName}";

                decimal? gpa = classYear == 1
                    ? null
                    : Math.Round(1.70m + ((globalIndex * 19 + j * 7) % 223) / 100m, 2);

                bool canGraduate = classYear == 4 && gpa >= 2.00m && (j % 3 != 0);
                string status = canGraduate ? "Mezun Olabilir" : "Aktif";

                list.Add(CreateStudent(studentNumber, spec.RegistryNumber, fullName, classYear, gpa, status, canGraduate, spec.EducationType));
            }
        }

        return list;
    }

    private static ObisStudent CreateStudent(
        string studentNumber,
        string advisorRegistry,
        string fullName,
        int classYear,
        decimal? gpa,
        string academicStatus,
        bool canGraduate,
        int educationType) =>
        new()
        {
            StudentNumber = studentNumber,
            AdvisorRegistryNumber = advisorRegistry,
            FullName = fullName,
            Faculty = FacultyName,
            Department = DepartmentName,
            DepartmentCode = DepartmentCode,
            ClassYear = classYear,
            Gpa = gpa,
            AcademicStatus = academicStatus,
            CanGraduate = canGraduate,
            EducationType = educationType
        };
}
