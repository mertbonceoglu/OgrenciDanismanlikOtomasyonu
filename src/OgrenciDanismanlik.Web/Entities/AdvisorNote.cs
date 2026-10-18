using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Danışmanın öğrenci hakkında aldığı not (görüş, hatırlatma vb.).
/// Not öğrenciye bağlı olduğu için danışman değişse bile yeni danışman eski notları görür.
/// Notu sadece yazan danışman düzenleyebilir/silebilir. Öğrenciler notları göremez.
/// </summary>
public class AdvisorNote : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    /// <summary>Notu yazan danışman.</summary>
    public int AuthorId { get; set; }
    public Advisor Author { get; set; } = null!;

    public string Content { get; set; } = null!;

    /// <summary>İsteğe bağlı hatırlatma tarihi. Doluysa danışman panelinde "yaklaşan hatırlatmalar"da görünür.</summary>
    public DateTime? ReminderDate { get; set; }
}
