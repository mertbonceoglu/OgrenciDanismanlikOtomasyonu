using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Sisteme giriş yapan kullanıcı kaydı (yönetici, danışman, öğrenci).
/// Şifreler veritabanında TUTULMAZ; kimlik doğrulama bağımsız okul web servisi üzerinden true/false olarak yapılır.
/// </summary>
public class User : BaseEntity
{
    /// <summary>Kurumsal giriş kullanıcı adı (e-posta). Yönetici/Danışman: @selcuk.edu.tr, Öğrenci: @ogr.selcuk.edu.tr.</summary>
    public string UserName { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    public Advisor? Advisor { get; set; }
    public Student? Student { get; set; }
}
