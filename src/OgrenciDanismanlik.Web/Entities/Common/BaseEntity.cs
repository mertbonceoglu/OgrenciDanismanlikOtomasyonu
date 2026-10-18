namespace OgrenciDanismanlik.Web.Entities.Common;

/// <summary>
/// Tüm tabloların ortak alanları. CreatedAt / UpdatedAt değerleri
/// AppDbContext.SaveChanges içinde otomatik doldurulur.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
