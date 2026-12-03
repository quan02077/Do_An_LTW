using DoAnLTW.Data;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public class BannerImageSyncService(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<BannerImageSyncService> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => PreloadAsync(stoppingToken);

    public async Task PreloadAsync(CancellationToken stoppingToken = default)
    {
        if (string.IsNullOrWhiteSpace(config["Pixabay:ApiKey"])) return;
        foreach (var query in BannerImageService.AllQueries)
        {
            if (stoppingToken.IsCancellationRequested) break;
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
                var hash = BannerImageService.HashFor(query);
                if (await db.BannerAnhCaches.AnyAsync(x => x.Hash == hash, stoppingToken)) continue;
                var service = (BannerImageService)scope.ServiceProvider.GetRequiredService<IBannerImageService>();
                await service.PreloadQueryAsync(query, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Không tải sẵn được ảnh banner cho {Query}", query); }
        }
    }
}
