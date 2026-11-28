using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace OgrenciDanismanlik.Web.Infrastructure;

public static class EnumExtensions
{
    /// <summary>Enum değerinin [Display(Name = "...")] ile verilmiş Türkçe adını döner. [Flags] çoklu seçimleri destekler.</summary>
    public static string GetDisplayName(this Enum value)
    {
        var type = value.GetType();

        if (type.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            var intVal = Convert.ToInt64(value);
            if (intVal == 0)
            {
                var zeroMember = type.GetMember(value.ToString()).FirstOrDefault();
                return zeroMember?.GetCustomAttribute<DisplayAttribute>()?.Name ?? "Yok";
            }

            var names = new List<string>();
            foreach (Enum flag in Enum.GetValues(type))
            {
                var flagInt = Convert.ToInt64(flag);
                if (flagInt != 0 && (intVal & flagInt) == flagInt)
                {
                    var member = type.GetMember(flag.ToString()).FirstOrDefault();
                    names.Add(member?.GetCustomAttribute<DisplayAttribute>()?.Name ?? flag.ToString());
                }
            }

            if (names.Count > 0)
                return string.Join(", ", names);
        }

        var singleMember = type.GetMember(value.ToString()).FirstOrDefault();
        return singleMember?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
    }
}
