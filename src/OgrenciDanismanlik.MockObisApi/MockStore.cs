namespace OgrenciDanismanlik.MockObisApi;

public sealed record ObisAdvisorDto(
    string Title,
    string FullName,
    string Email,
    string DepartmentCode,
    string DepartmentName,
    string FacultyName,
    bool IsActive);

public sealed record ObisStudentDto(
    string FullName,
    string Faculty,
    string Department,
    string DepartmentCode,
    int ClassYear,
    decimal? Gpa,
    string AcademicStatus,
    bool CanGraduate,
    int EducationType);

public sealed record AuthVerifyRequest(string? Email, string? UserName, string Password);

public sealed record AuthVerifyResponse(bool IsAuthenticated);

public sealed record AcademicCalendarDto(
    string AcademicYear,
    string SemesterName,
    string StartDate,
    string EndDate);

public sealed class MockStore
{
    public const string FacultyCode = "330000";
    public const string FacultyName = "Teknoloji Fakültesi";
    public const string DepartmentCode = "331100";
    public const string DepartmentName = "Bilgisayar Mühendisliği";
    public const string DepartmentHeadTitle = "Prof. Dr.";
    public const string DepartmentHeadName = "Kemal Özkan";
    public const string DepartmentHeadEmail = "kemal.ozkan@selcuk.edu.tr";

    // Şifreler yalnızca okulun kendi kimlik doğrulama servisinde tutulur; dışarı asla döndürülmez, rol bilgisi verilmez.
    private readonly Dictionary<string, string> _credentials = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, ObisAdvisorDto> Advisors { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, (string AdvisorRegistryNumber, ObisStudentDto Data)> Students { get; } = new(StringComparer.OrdinalIgnoreCase);

    public AcademicCalendarDto CurrentCalendar { get; } = new(
        "2026-2027",
        "Güz Dönemi",
        "2026-09-21",
        "2027-01-08");

    public MockStore()
    {
        SeedAdvisors();
        SeedStudents();
        SeedAdminCredentials();
    }

    private void SeedAdminCredentials()
    {
        _credentials[DepartmentHeadEmail] = "Admin123!";
    }

    private sealed record AdvisorSeedSpec(
        string Registry,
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

    private void SeedAdvisors()
    {
        foreach (var item in AdvisorSpecs)
        {
            Advisors[item.Registry] = new ObisAdvisorDto(
                item.Title,
                item.FullName,
                item.Email,
                DepartmentCode,
                DepartmentName,
                FacultyName,
                true);

            _credentials[item.Email] = "Danisman123!";
        }
    }

    private void SeedStudents()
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

        for (int advisorIndex = 0; advisorIndex < AdvisorSpecs.Length; advisorIndex++)
        {
            var spec = AdvisorSpecs[advisorIndex];
            for (int j = 0; j < 60; j++)
            {
                if (advisorIndex == 0 && j == 0)
                {
                    AddStudent("250101001", spec.Registry, "Elif Yıldız", 1, null, "Aktif", false, 1);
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

                AddStudent(studentNumber, spec.Registry, fullName, classYear, gpa, status, canGraduate, spec.EducationType);
            }
        }
    }

    private void AddStudent(
        string studentNumber,
        string advisorRegistryNumber,
        string fullName,
        int classYear,
        decimal? gpa,
        string academicStatus,
        bool canGraduate,
        int educationType)
    {
        Students[studentNumber] = (
            advisorRegistryNumber,
            new ObisStudentDto(
                fullName,
                FacultyName,
                DepartmentName,
                DepartmentCode,
                classYear,
                gpa,
                academicStatus,
                canGraduate,
                educationType));

        _credentials[$"{studentNumber}@ogr.selcuk.edu.tr"] = "Ogrenci123!";
    }

    public AuthVerifyResponse VerifyCredentials(string? loginOrEmail, string password)
    {
        if (string.IsNullOrWhiteSpace(loginOrEmail) || string.IsNullOrWhiteSpace(password))
            return new AuthVerifyResponse(false);

        if (_credentials.TryGetValue(loginOrEmail.Trim(), out var expectedPassword) && expectedPassword == password)
            return new AuthVerifyResponse(true);

        return new AuthVerifyResponse(false);
    }
}
