using OgrenciDanismanlik.Web.Entities.Common;

namespace OgrenciDanismanlik.Web.Entities;

/// <summary>
/// Sisteme giriş yapan her kişi (yönetici, danışman, öğrenci) bir User kaydına sahiptir.
/// Role'e göre Advisor veya Student tablosunda ek bilgileri bulunur.
/// </summary>
public class User : BaseEntity
{
    /// <summary>Giriş adı. Admin: serbest, Danışman: sicil no, Öğrenci: öğrenci no.</summary>
    public string UserName { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>true ise kullanıcı giriş yaptıktan sonra önce şifresini değiştirmek zorundadır.</summary>
    public bool MustChangePassword { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public Advisor? Advisor { get; set; }
    public Student? Student { get; set; }
}
