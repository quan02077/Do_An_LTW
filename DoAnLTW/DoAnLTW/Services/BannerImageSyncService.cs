using DoAnLTW.Data;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public class BannerImageSyncService(IServiceScopeFactory scopes, IConfiguration config, IWebHostEnvironment environment,
    ILogger<BannerImageSyncService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        await PreloadAsync(stoppingToken);
    }

    public async Task PreloadAsync(CancellationToken stoppingToken = default)
    {
        try { await PreloadCoreAsync(stoppingToken); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception ex) { logger.LogWarning(ex, "Không nạp được ảnh banner khi khởi động"); }
    }

    private async Task PreloadCoreAsync(CancellationToken stoppingToken)
    {
        await LoadSeedAsync(stoppingToken);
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

    public async Task LoadSeedAsync(CancellationToken ct = default)
    {
        var folder = Path.Combine(environment.ContentRootPath, "Data", "SeedImages", "holidays");
        if (!Directory.Exists(folder)) return;
        foreach (var path in Directory.EnumerateFiles(folder, "*.jpg"))
        {
            if (ct.IsCancellationRequested) break;
            try
            {
                var key = Path.GetFileNameWithoutExtension(path);
                if (!System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-z0-9]+(?:-[a-z0-9]+)*$")) continue;
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
                if (await db.BannerAnhCaches.AnyAsync(x => x.Khoa == key, ct)) continue;
                var info = new FileInfo(path);
                if (info.Length is < 3 or > 6_000_000) continue;
                var bytes = await File.ReadAllBytesAsync(path, ct);
                if (bytes[0] != 0xff || bytes[1] != 0xd8) continue;
                db.BannerAnhCaches.Add(new DoAnLTW.Models.BannerAnh
                {
                    Hash = BannerImageService.HashFor("seed:" + key), Khoa = key, TuKhoa = key,
                    DuLieu = bytes, CreditUrl = "", NguonAnh = "seed", ContentType = "image/jpeg",
                    CapNhatLuc = DateTime.UtcNow
                });
                await db.SaveChangesAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Không nạp được ảnh seed {Path}", path); }
        }
    }
}
