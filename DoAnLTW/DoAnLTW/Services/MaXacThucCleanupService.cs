using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public sealed class MaXacThucCleanupService(
    IServiceScopeFactory scopes, IConfiguration configuration, TimeProvider clock,
    ILogger<MaXacThucCleanupService> logger) : BackgroundService
{
    public static async Task<int> CleanupAsync(DbContext_TuiXach db, DateTime now, CancellationToken ct = default)
    {
        var oldOtp = now - TimeSpan.FromHours(24);
        var stale = db.MaXacThucs.Where(x =>
            (x.Loai == MaXacThuc.DatLaiMatKhau && (x.HetHan <= now || x.DaDungLuc != null)) ||
            (x.Loai == MaXacThuc.XacMinhEmail && (x.HetHan <= oldOtp || x.DaDungLuc != null)));
        if (db.Database.IsRelational()) return await stale.ExecuteDeleteAsync(ct);
        var rows = await stale.ToListAsync(ct);
        db.MaXacThucs.RemoveRange(rows);
        await db.SaveChangesAsync(ct);
        return rows.Count;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var hours = configuration.GetValue("Auth:VerificationCleanupHours", 1.0);
        var interval = TimeSpan.FromHours(hours > 0 ? hours : 1);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
                var count = await CleanupAsync(db, clock.GetUtcNow().UtcDateTime, stoppingToken);
                if (count > 0) logger.LogInformation("Đã dọn {Count} mã xác thực hết hạn hoặc đã dùng.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Không dọn được mã xác thực; sẽ thử lại."); }
            try { await Task.Delay(interval, clock, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
