using System.Collections.Concurrent;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Services;

public static class ApiCacheSources
{
    public const string VietQr = "vietqr";
    public const string OsmTile = "osm-tile";
    public const string Nominatim = "nominatim";
    public const string Llm = "llm";
}

public sealed class ApiCacheOptions
{
    public const string SectionName = "ApiCache";

    public int MaxEntryBytes { get; set; } = 512 * 1024;
    public long DefaultMaxSourceBytes { get; set; } = 32L * 1024 * 1024;
    public TimeSpan TouchThreshold { get; set; } = TimeSpan.FromMinutes(5);
    public TimeSpan BackgroundGracePeriod { get; set; } = TimeSpan.FromDays(7);

    public Dictionary<string, long> MaxBytesPerSource { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        [ApiCacheSources.OsmTile] = 64L * 1024 * 1024,
        [ApiCacheSources.Nominatim] = 16L * 1024 * 1024,
        [ApiCacheSources.VietQr] = 16L * 1024 * 1024,
        [ApiCacheSources.Llm] = 8L * 1024 * 1024
    };

    public long GetMaxSourceBytes(string nguon) =>
        MaxBytesPerSource.TryGetValue(nguon, out var limit) && limit > 0
            ? limit
            : DefaultMaxSourceBytes;
}

public record ApiCacheFetchResult(byte[] Data, string ContentType);

public record ApiCacheItem(
    byte[] Data,
    string ContentType,
    DateTime CreatedUtc,
    DateTime? ExpiresUtc,
    bool FromCache,
    bool IsStale);

public interface IApiCacheService
{
    Task<ApiCacheItem?> GetOrFetchAsync(
        string khoa,
        string nguon,
        TimeSpan? ttl,
        Func<CancellationToken, Task<ApiCacheFetchResult?>> fetcher,
        CancellationToken ct = default);

    Task<ApiCacheItem?> GetCachedAsync(
        string khoa,
        bool allowExpired = true,
        CancellationToken ct = default);

    Task<int> CleanupExpiredAsync(
        TimeSpan? gracePeriod = null,
        CancellationToken ct = default);
}

public sealed class ApiCacheService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    IOptions<ApiCacheOptions> options,
    ILogger<ApiCacheService> logger) : IApiCacheService
{
    private sealed class KeyLock
    {
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        public int RefCount;
    }

    private readonly ConcurrentDictionary<string, KeyLock> _locks = new(StringComparer.Ordinal);

    internal int ActiveLockCount => _locks.Count;

    public async Task<ApiCacheItem?> GetCachedAsync(
        string khoa,
        bool allowExpired = true,
        CancellationToken ct = default)
    {
        var normalizedKey = NormalizeKey(khoa);
        if (normalizedKey is null) return null;

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var entry = await ReadEntryAsync(normalizedKey, ct);
        if (entry is null) return null;

        var expired = IsExpired(entry, now);
        if (expired && !allowExpired) return null;

        await TouchIfNeededAsync(entry, now, ct);
        return ToItem(entry, fromCache: true, isStale: expired);
    }

    public async Task<ApiCacheItem?> GetOrFetchAsync(
        string khoa,
        string nguon,
        TimeSpan? ttl,
        Func<CancellationToken, Task<ApiCacheFetchResult?>> fetcher,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(fetcher);

        var normalizedKey = NormalizeKey(khoa)
            ?? throw new ArgumentException("Khóa cache không hợp lệ.", nameof(khoa));
        var normalizedSource = NormalizeSource(nguon)
            ?? throw new ArgumentException("Nguồn cache không hợp lệ.", nameof(nguon));

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var existing = await ReadEntryAsync(normalizedKey, ct);
        if (existing is not null && !IsExpired(existing, now))
        {
            await TouchIfNeededAsync(existing, now, ct);
            return ToItem(existing, fromCache: true, isStale: false);
        }

        var keyLock = AcquireLockObject(normalizedKey);
        var acquired = false;
        try
        {
            await keyLock.Semaphore.WaitAsync(ct);
            acquired = true;
            now = timeProvider.GetUtcNow().UtcDateTime;
            var latest = await ReadEntryAsync(normalizedKey, ct);
            if (latest is not null && !IsExpired(latest, now))
            {
                await TouchIfNeededAsync(latest, now, ct);
                return ToItem(latest, fromCache: true, isStale: false);
            }

            ApiCacheFetchResult? fetched;
            try
            {
                fetched = await fetcher(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Gọi API ngoài thất bại cho khóa {Khoa} (nguồn {Nguon}).", normalizedKey, normalizedSource);
                if (latest is not null)
                {
                    await TouchIfNeededAsync(latest, now, ct);
                    return ToItem(latest, fromCache: true, isStale: true);
                }
                return null;
            }

            if (fetched is null || fetched.Data is null || fetched.Data.Length == 0)
            {
                if (latest is not null)
                {
                    await TouchIfNeededAsync(latest, now, ct);
                    return ToItem(latest, fromCache: true, isStale: true);
                }
                return null;
            }

            var contentType = NormalizeContentType(fetched.ContentType);
            var cfg = options.Value;
            if (fetched.Data.Length > cfg.MaxEntryBytes)
            {
                logger.LogWarning(
                    "Bỏ qua lưu ApiCache cho {Khoa} ({Nguon}) vì kích thước {Size} vượt giới hạn {Limit} byte.",
                    normalizedKey, normalizedSource, fetched.Data.Length, cfg.MaxEntryBytes);
                return new ApiCacheItem(fetched.Data, contentType, now, ttl.HasValue ? now + ttl.Value : null, FromCache: false, IsStale: false);
            }

            var saved = await UpsertAndEnforceQuotaAsync(normalizedKey, normalizedSource, contentType, fetched.Data, ttl, ct);
            return saved;
        }
        finally
        {
            if (acquired)
                keyLock.Semaphore.Release();
            ReleaseLockObject(normalizedKey, keyLock);
        }
    }

    public async Task<int> CleanupExpiredAsync(TimeSpan? gracePeriod = null, CancellationToken ct = default)
    {
        var cutoff = timeProvider.GetUtcNow().UtcDateTime - (gracePeriod ?? TimeSpan.Zero);
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();

        if (db.Database.IsRelational())
        {
            return await db.ApiCaches
                .Where(x => x.HetHanLuc != null && x.HetHanLuc <= cutoff)
                .ExecuteDeleteAsync(ct);
        }

        var expired = await db.ApiCaches
            .Where(x => x.HetHanLuc != null && x.HetHanLuc <= cutoff)
            .ToListAsync(ct);
        if (expired.Count == 0) return 0;

        db.ApiCaches.RemoveRange(expired);
        try
        {
            await db.SaveChangesAsync(ct);
            return expired.Count;
        }
        catch (DbUpdateConcurrencyException)
        {
            return 0;
        }
    }

    private async Task<ApiCacheEntry?> ReadEntryAsync(string khoa, CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            return await db.ApiCaches.AsNoTracking().FirstOrDefaultAsync(x => x.Khoa == khoa, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không đọc được ApiCache cho khóa {Khoa}.", khoa);
            return null;
        }
    }

    private async Task TouchIfNeededAsync(ApiCacheEntry entry, DateTime now, CancellationToken ct)
    {
        var threshold = options.Value.TouchThreshold;
        if (threshold > TimeSpan.Zero && now - entry.LanTruyCapCuoi < threshold)
            return;

        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            if (db.Database.IsRelational())
            {
                await db.ApiCaches
                    .Where(x => x.Id == entry.Id && x.LanTruyCapCuoi < now)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.LanTruyCapCuoi, now), ct);
            }
            else
            {
                var tracked = await db.ApiCaches.FirstOrDefaultAsync(x => x.Id == entry.Id, ct);
                if (tracked is not null && tracked.LanTruyCapCuoi < now)
                {
                    tracked.LanTruyCapCuoi = now;
                    await db.SaveChangesAsync(ct);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Bỏ qua cập nhật LanTruyCapCuoi cho {Khoa}.", entry.Khoa);
        }
    }

    private async Task<ApiCacheItem> UpsertAndEnforceQuotaAsync(
        string khoa,
        string nguon,
        string contentType,
        byte[] data,
        TimeSpan? ttl,
        CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        DateTime? expiresUtc = ttl.HasValue ? now + ttl.Value : null;

        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();

            var row = await db.ApiCaches.FirstOrDefaultAsync(x => x.Khoa == khoa, ct);
            if (row is null)
            {
                row = new ApiCacheEntry
                {
                    Khoa = khoa,
                    Nguon = nguon,
                    ContentType = contentType,
                    DuLieu = data,
                    TaoLuc = now,
                    HetHanLuc = expiresUtc,
                    LanTruyCapCuoi = now,
                    KichThuoc = data.Length
                };
                db.ApiCaches.Add(row);
            }
            else
            {
                row.Nguon = nguon;
                row.ContentType = contentType;
                row.DuLieu = data;
                row.TaoLuc = now;
                row.HetHanLuc = expiresUtc;
                row.LanTruyCapCuoi = now;
                row.KichThuoc = data.Length;
            }

            await db.SaveChangesAsync(ct);
            await EnforceSourceQuotaAsync(db, nguon, khoa, now, ct);
            return new ApiCacheItem(data, contentType, now, expiresUtc, FromCache: false, IsStale: false);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            logger.LogInformation("Đụng độ ghi trùng khóa ApiCache {Khoa}; đọc lại bản ghi đã tồn tại.", khoa);
            var existing = await ReadEntryAsync(khoa, ct);
            if (existing is not null)
                return ToItem(existing, fromCache: true, isStale: false);

            return new ApiCacheItem(data, contentType, now, expiresUtc, FromCache: false, IsStale: false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không lưu được ApiCache cho {Khoa} ({Nguon}); vẫn trả kết quả vừa tải.", khoa, nguon);
            return new ApiCacheItem(data, contentType, now, expiresUtc, FromCache: false, IsStale: false);
        }
    }

    private async Task EnforceSourceQuotaAsync(
        DbContext_TuiXach db,
        string nguon,
        string keepKhoa,
        DateTime now,
        CancellationToken ct)
    {
        var limit = options.Value.GetMaxSourceBytes(nguon);
        if (limit <= 0) return;

        var totalBytes = await db.ApiCaches
            .AsNoTracking()
            .Where(x => x.Nguon == nguon)
            .SumAsync(x => (long)x.KichThuoc, ct);
        if (totalBytes <= limit) return;

        if (db.Database.IsRelational())
        {
            await db.ApiCaches
                .Where(x => x.Nguon == nguon && x.Khoa != keepKhoa && x.HetHanLuc != null && x.HetHanLuc <= now)
                .ExecuteDeleteAsync(ct);

            totalBytes = await db.ApiCaches
                .AsNoTracking()
                .Where(x => x.Nguon == nguon)
                .SumAsync(x => (long)x.KichThuoc, ct);
            if (totalBytes <= limit) return;

            var candidates = await db.ApiCaches
                .AsNoTracking()
                .Where(x => x.Nguon == nguon && x.Khoa != keepKhoa)
                .OrderBy(x => x.LanTruyCapCuoi)
                .ThenBy(x => x.Id)
                .Select(x => new { x.Id, x.KichThuoc })
                .Take(256)
                .ToListAsync(ct);

            var idsToDelete = new List<int>();
            foreach (var item in candidates)
            {
                if (totalBytes <= limit) break;
                idsToDelete.Add(item.Id);
                totalBytes -= item.KichThuoc;
            }

            if (idsToDelete.Count > 0)
            {
                await db.ApiCaches
                    .Where(x => idsToDelete.Contains(x.Id))
                    .ExecuteDeleteAsync(ct);
            }
            return;
        }

        var rows = await db.ApiCaches
            .Where(x => x.Nguon == nguon && x.Khoa != keepKhoa)
            .OrderBy(x => x.HetHanLuc != null && x.HetHanLuc <= now ? 0 : 1)
            .ThenBy(x => x.LanTruyCapCuoi)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

        var removedAny = false;
        foreach (var item in rows)
        {
            if (totalBytes <= limit) break;
            db.ApiCaches.Remove(item);
            totalBytes -= item.KichThuoc;
            removedAny = true;
        }

        if (removedAny)
        {
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { }
        }
    }

    private KeyLock AcquireLockObject(string key)
    {
        while (true)
        {
            var entry = _locks.GetOrAdd(key, static _ => new KeyLock());
            lock (entry)
            {
                if (entry.RefCount >= 0)
                {
                    entry.RefCount++;
                    return entry;
                }
            }
        }
    }

    private void ReleaseLockObject(string key, KeyLock entry)
    {
        lock (entry)
        {
            entry.RefCount--;
            if (entry.RefCount == 0)
            {
                entry.RefCount = -1;
                _locks.TryRemove(new KeyValuePair<string, KeyLock>(key, entry));
            }
        }
    }

    private static bool IsExpired(ApiCacheEntry entry, DateTime now) =>
        entry.HetHanLuc.HasValue && entry.HetHanLuc.Value <= now;

    private static ApiCacheItem ToItem(ApiCacheEntry entry, bool fromCache, bool isStale) =>
        new(entry.DuLieu, entry.ContentType, entry.TaoLuc, entry.HetHanLuc, fromCache, isStale);

    private static string? NormalizeKey(string? khoa)
    {
        if (string.IsNullOrWhiteSpace(khoa)) return null;
        var trimmed = khoa.Trim();
        return trimmed.Length <= ApiCacheEntry.MaxKhoa ? trimmed : null;
    }

    private static string? NormalizeSource(string? nguon)
    {
        if (string.IsNullOrWhiteSpace(nguon)) return null;
        var trimmed = nguon.Trim().ToLowerInvariant();
        return trimmed.Length <= ApiCacheEntry.MaxNguon ? trimmed : null;
    }

    private static string NormalizeContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType)) return "application/octet-stream";
        var trimmed = contentType.Trim();
        return trimmed.Length <= ApiCacheEntry.MaxContentType ? trimmed : trimmed[..ApiCacheEntry.MaxContentType];
    }

    internal static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        Exception? current = ex;
        while (current is not null)
        {
            if (current is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
                return true;
            current = current.InnerException;
        }
        return false;
    }
}
