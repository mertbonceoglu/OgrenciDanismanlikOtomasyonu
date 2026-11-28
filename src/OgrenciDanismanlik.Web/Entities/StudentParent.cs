using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Bilgi Formu - 3. Bölüm: Anne ve Baba bilgileri.
/// Anne ve baba için alanlar aynı olduğundan tek tabloda ParentType ile ayrılır.
/// Her öğrencinin en fazla 1 anne + 1 baba kaydı olur.
/// </summary>
public class StudentParent : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public ParentType ParentType { get; set; }

    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public ParentEmploymentStatus? EmploymentStatus { get; set; }
    public string? Occupation { get; set; }
    public bool? HasSocialSecurity { get; set; }
    public string? Workplace { get; set; }
    public decimal? MonthlyIncome { get; set; }
    public EducationLevel? EducationLevel { get; set; }

    public bool IsAlive { get; set; } = true;
    public int? DeathYear { get; set; }
}
