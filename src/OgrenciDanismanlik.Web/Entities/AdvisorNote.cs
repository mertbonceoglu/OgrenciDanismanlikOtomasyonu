using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Danışmanın öğrenci ile yaptığı görüşme ve aldığı not kaydı.
/// Öğrenciye bağlı olduğu için danışman değişse bile yeni danışman eski notları ve yazan danışman adını görür.
/// </summary>
public class AdvisorNote : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public int AuthorId { get; set; }
    public Advisor Author { get; set; } = null!;

    /// <summary>Notu yazan danışmanın unvan + ad soyadı (danışman değişse bile veritabanında kalıcı saklanır).</summary>
    public string AuthorName { get; set; } = "";

    public AdvisorNoteCategory Category { get; set; } = AdvisorNoteCategory.General;

    public string Subject { get; set; } = "";
    public string Content { get; set; } = null!;
    public DateTime MeetingDate { get; set; } = DateTime.Now;
    public DateTime? ReminderDate { get; set; }
}
