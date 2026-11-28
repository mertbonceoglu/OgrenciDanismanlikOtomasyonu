using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Services;

/// <summary>
/// Sistem ayarlarını (aktif öğretim yılı, dönem, net asgari ücret ve burs puanlama kriterleri) okur ve günceller.
/// </summary>
public class SystemSettingService(AppDbContext db)
{
    public async Task<SystemSetting> GetOrCreateAsync(CancellationToken ct = default)
    {
        var setting = await db.SystemSettings.OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        if (setting is not null)
            return setting;

        setting = new SystemSetting();
        db.SystemSettings.Add(setting);
        await db.SaveChangesAsync(ct);
        return setting;
    }
}
