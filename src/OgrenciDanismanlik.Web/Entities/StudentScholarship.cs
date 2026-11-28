using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Öğrencinin diğer kurum/vakıf/belediyelerden aldığı burslar (ayrı ayrı tutulur).</summary>
public class StudentScholarship : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public string InstitutionName { get; set; } = null!;
    public decimal MonthlyAmount { get; set; }
}
