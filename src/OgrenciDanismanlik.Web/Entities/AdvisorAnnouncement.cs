using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Danışmanın kendi öğrencilerine yayınladığı toplu duyuru veya tek bir öğrenciye özel görüşme çağrısı.
/// TargetStudentId null ise danışmanın tüm aktif öğrencilerine gösterilir.
/// </summary>
public class AdvisorAnnouncement : BaseEntity
{
    public int AdvisorId { get; set; }
    public Advisor Advisor { get; set; } = null!;

    /// <summary>Doluysa sadece seçilen öğrenciye gösterilir; null ise danışmanın tüm aktif öğrencilerine gösterilir.</summary>
    public int? TargetStudentId { get; set; }
    public Student? TargetStudent { get; set; }

    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
