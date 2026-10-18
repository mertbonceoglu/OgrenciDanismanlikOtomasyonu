using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>Danışman öğretim elemanı.</summary>
public class Advisor : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Sicil numarası. OBİS'ten danışmanlık yapılan öğrenciler bu numara ile çekilir.</summary>
    public string RegistryNumber { get; set; } = null!;

    /// <summary>Unvan (Prof. Dr., Doç. Dr., Dr. Öğr. Üyesi, Arş. Gör. ...).</summary>
    public string? Title { get; set; }

    public int DepartmentId { get; set; }
    public Unit Department { get; set; } = null!;

    /// <summary>Şu an bu danışmana bağlı öğrenciler.</summary>
    public ICollection<Student> Students { get; set; } = new List<Student>();

    /// <summary>Unvan + ad soyad, örn: "Dr. Öğr. Üyesi Ali Yılmaz".</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Title) ? User.FullName : $"{Title} {User.FullName}";
}
