using System.ComponentModel.DataAnnotations;

namespace OgrenciDanismanlik.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Kurumsal e-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir kurumsal e-posta adresi giriniz.")]
    [Display(Name = "Kurumsal E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
