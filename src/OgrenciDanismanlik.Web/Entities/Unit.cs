using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Birim ağacı. Kendi kendine referans veren (self-referencing) tek tablo:
/// Üniversite (ParentId = null) > Fakülte > Bölüm.
/// Şu an sadece tek fakülte kullanılıyor; ileride başka fakülteler eklenmek
/// istenirse kod değişikliğine gerek kalmadan yeni kayıt eklemek yeterlidir.
/// </summary>
public class Unit : BaseEntity
{
    public string Name { get; set; } = null!;

    /// <summary>OBİS'teki birim kodu. Senkronizasyonda öğrencinin bölümünü eşleştirmek için kullanılır.</summary>
    public string? Code { get; set; }

    public UnitType Type { get; set; }
    public bool IsActive { get; set; } = true;

    public int? ParentId { get; set; }
    public Unit? Parent { get; set; }
    public ICollection<Unit> Children { get; set; } = new List<Unit>();
}
