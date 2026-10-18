using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Her OBİS senkronizasyon çalışmasının sonucu. Yönetici panelinde gösterilir.</summary>
public class ObisSyncLog : BaseEntity
{
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public bool IsSuccess { get; set; }

    /// <summary>"Otomatik" veya senkronizasyonu elle başlatan kullanıcının adı.</summary>
    public string TriggeredBy { get; set; } = null!;

    public int CreatedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int AdvisorChangedCount { get; set; }
    public int DeactivatedCount { get; set; }

    public string? ErrorMessage { get; set; }
}
