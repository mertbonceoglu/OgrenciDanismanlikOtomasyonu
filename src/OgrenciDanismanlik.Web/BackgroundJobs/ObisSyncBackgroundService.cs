using Microsoft.Extensions.Options;
using OgrenciDanismanlik.Web.Integrations.Obis;
using OgrenciDanismanlik.Web.Services;

namespace OgrenciDanismanlik.Web.BackgroundJobs;

/// <summary>
/// Uygulama ayakta olduğu sürece OBİS senkronizasyonunu belirli aralıklarla
/// (Obis:SyncIntervalMinutes) otomatik çalıştıran arka plan servisi.
/// Uygulama açıldıktan kısa süre sonra ilk senkronizasyonu yapar.
/// </summary>
public class ObisSyncBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ObisOptions> options,
    ILogger<ObisSyncBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalMinutes = options.Value.SyncIntervalMinutes;
        if (intervalMinutes <= 0)
        {
            logger.LogInformation("Otomatik OBİS senkronizasyonu kapalı (SyncIntervalMinutes = 0).");
            return;
        }

        // Uygulamanın tamamen açılmasını bekle.
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(intervalMinutes));
        do
        {
            await RunSyncAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunSyncAsync(CancellationToken ct)
    {
        try
        {
            // DbContext "scoped" olduğu için her çalışmada yeni bir scope açılır.
            using var scope = scopeFactory.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ObisSyncService>();
            var result = await syncService.SyncAllAsync("Otomatik", ct);

            if (result is not null)
                logger.LogInformation(
                    "OBİS senkronizasyonu bitti. Yeni: {Created}, Güncellenen: {Updated}, Danışman değişen: {Changed}, Pasife alınan: {Deactivated}",
                    result.CreatedCount, result.UpdatedCount, result.AdvisorChangedCount, result.DeactivatedCount);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Otomatik OBİS senkronizasyonu çalıştırılamadı.");
        }
    }
}
