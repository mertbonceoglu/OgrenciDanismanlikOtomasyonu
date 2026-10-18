using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace OgrenciDanismanlik.Web.Infrastructure;

public static class EnumExtensions
{
    /// <summary>Enum değerinin [Display(Name = "...")] ile verilmiş Türkçe adını döner.</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
    }
}
