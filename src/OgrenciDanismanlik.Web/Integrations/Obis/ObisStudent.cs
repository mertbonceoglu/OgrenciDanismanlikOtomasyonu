namespace OgrenciDanismanlik.Web.Integrations.Obis;

/// <summary>1. Web Servisinden (sicil no -> öğrenci listesi) gelen iç içe öğrenci verisi.</summary>
public class ObisStudent
{
    public string StudentNumber { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Faculty { get; set; } = null!;
    public string Department { get; set; } = null!;
    public string DepartmentCode { get; set; } = null!;
    public int ClassYear { get; set; } = 1;
    public decimal? Gpa { get; set; }

    /// <summary>"Aktif", "Mezun Olabilir", "Mezun" veya "Pasif".</summary>
    public string AcademicStatus { get; set; } = "Aktif";
    public bool CanGraduate { get; set; }
    public int EducationType { get; set; } = 1;
    public string? AdvisorRegistryNumber { get; set; }

    public bool IsActive =>
        string.Equals(AcademicStatus, "Aktif", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(AcademicStatus, "Mezun Olabilir", StringComparison.OrdinalIgnoreCase);

    public (string FirstName, string LastName) SplitName()
    {
        var parts = (FullName ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return ("Öğrenci", "");
        if (parts.Length == 1) return (parts[0], "");
        return (string.Join(' ', parts[..^1]), parts[^1]);
    }
}

/// <summary>2. Web Servisinden (6 haneli bölüm kodu -> hocalar) gelen iç içe danışman verisi.</summary>
public class ObisAdvisor
{
    public string RegistryNumber { get; set; } = null!;
    public string? Title { get; set; }
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string DepartmentCode { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}

/// <summary>3. Web Servisinden (kurumsal e-posta doğrulama -> true/false) dönen yanıt. Rol bilgisi içermez.</summary>
public class ObisAuthResult
{
    public bool IsAuthenticated { get; set; }
}

public class ObisAcademicCalendar
{
    public string AcademicYear { get; set; } = "2026-2027";
    public string SemesterName { get; set; } = "Güz Dönemi";
    public DateOnly StartDate { get; set; } = new(2026, 9, 21);
    public DateOnly EndDate { get; set; } = new(2027, 1, 8);
}
