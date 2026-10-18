using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Danışman atama geçmişi. Öğrencinin danışmanı her değiştiğinde eski kaydın
/// EndDate'i doldurulur ve yeni bir kayıt açılır. EndDate = null olan kayıt güncel atamadır.
/// </summary>
public class AdvisorAssignment : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AdvisorId { get; set; }
    public Advisor Advisor { get; set; } = null!;

    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
