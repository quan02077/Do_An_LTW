using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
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
    public long MaxTotalBytes { get; set; } = 128L * 1024 * 1024;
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
    public long GetMaxSourceBytes(string source) =>
        MaxBytesPerSource.TryGetValue(source, out var limit) && limit > 0 ? limit : DefaultMaxSourceBytes;
}

public record ApiCacheFetchResult(byte[] Data, string ContentType);
public record ApiCacheItem(
    byte[] Data, string ContentType, DateTime CreatedUtc, DateTime? ExpiresUtc,
    bool FromCache, bool IsStale);

public interface IApiCacheService
{
    Task<ApiCacheItem?> GetOrFetchAsync(string khoa, string nguon, TimeSpan? ttl,
        Func<CancellationToken, Task<ApiCacheFetchResult?>> fetcher, CancellationToken ct = default);
    Task<ApiCacheItem?> GetCachedAsync(string khoa, bool allowExpired = true, CancellationToken ct = default);
}

public sealed class ApiCacheService : IApiCacheService, IDisposable
{
    private sealed class Entry
    {
        public required string Source { get; init; }
        public required ApiCacheItem Item { get; init; }
        public DateTime LastAccessUtc;
    }
    private sealed class KeyLock
    {
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        public int RefCount;
    }

    private readonly MemoryCache _cache;
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly object _entriesGate = new();
    private readonly ConcurrentDictionary<string, KeyLock> _locks = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private readonly ApiCacheOptions _options;
    private readonly ILogger<ApiCacheService> _logger;
    private long _totalBytes;
    internal int ActiveLockCount => _locks.Count;

    public ApiCacheService(TimeProvider timeProvider, IOptions<ApiCacheOptions> options,
        ILogger<ApiCacheService> logger)
    {
        _timeProvider = timeProvider;
        _options = options.Value;
        _logger = logger;
        _cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = Math.Max(1, _options.MaxTotalBytes) });
    }

    public Task<ApiCacheItem?> GetCachedAsync(string khoa, bool allowExpired = true,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var key = NormalizeKey(khoa);
        if (key is null) return Task.FromResult<ApiCacheItem?>(null);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        lock (_entriesGate)
        {
            var entry = Read(key, now);
            if (entry is null) return Task.FromResult<ApiCacheItem?>(null);
            var expired = IsExpired(entry, now);
            if (expired && !allowExpired) return Task.FromResult<ApiCacheItem?>(null);
            Touch(entry, now);
            return Task.FromResult<ApiCacheItem?>(entry.Item with { FromCache = true, IsStale = expired });
        }
    }

    public async Task<ApiCacheItem?> GetOrFetchAsync(string khoa, string nguon, TimeSpan? ttl,
        Func<CancellationToken, Task<ApiCacheFetchResult?>> fetcher, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(fetcher);
        var key = NormalizeKey(khoa) ?? throw new ArgumentException("Khóa cache không hợp lệ.", nameof(khoa));
        var source = NormalizeSource(nguon) ?? throw new ArgumentException("Nguồn cache không hợp lệ.", nameof(nguon));
        var fresh = await GetCachedAsync(key, false, ct);
        if (fresh is not null) return fresh;

        var keyLock = AcquireLockObject(key);
        var acquired = false;
        try
        {
            await keyLock.Semaphore.WaitAsync(ct);
            acquired = true;
            fresh = await GetCachedAsync(key, false, ct);
            if (fresh is not null) return fresh;

            var stale = await GetCachedAsync(key, true, ct);
            ApiCacheFetchResult? fetched;
            try { fetched = await fetcher(ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gọi API ngoài thất bại cho khóa {Khoa} (nguồn {Nguon}).", key, source);
                return stale is null ? null : stale with { IsStale = true };
            }
            if (fetched?.Data is not { Length: > 0 })
                return stale is null ? null : stale with { IsStale = true };

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var item = new ApiCacheItem(fetched.Data, NormalizeContentType(fetched.ContentType),
                now, ttl.HasValue ? now + ttl.Value : null, false, false);
            if (fetched.Data.Length > _options.MaxEntryBytes || fetched.Data.Length > _options.MaxTotalBytes
                || fetched.Data.Length > _options.GetMaxSourceBytes(source))
                return item;

            lock (_entriesGate)
            {
                Remove(key);
                foreach (var oldKey in _entries.Keys.ToArray())
                    Read(oldKey, now);
                while (_totalBytes + fetched.Data.Length > _options.MaxTotalBytes
                    || _entries.Where(x => x.Value.Source == source).Sum(x => (long)x.Value.Item.Data.Length)
                        + fetched.Data.Length > _options.GetMaxSourceBytes(source))
                {
                    var victim = _entries
                        .Where(x => x.Value.Source == source || _totalBytes + fetched.Data.Length > _options.MaxTotalBytes)
                        .OrderBy(x => IsExpired(x.Value, now) ? 0 : 1)
                        .ThenBy(x => x.Value.LastAccessUtc)
                        .Select(x => x.Key).FirstOrDefault();
                    if (victim is null) break;
                    Remove(victim);
                }
                var entry = new Entry { Source = source, Item = item, LastAccessUtc = now };
                _cache.Set(key, entry, new MemoryCacheEntryOptions
                {
                    Size = fetched.Data.Length,
                    AbsoluteExpirationRelativeToNow = ttl.HasValue
                        ? ttl.Value + _options.BackgroundGracePeriod
                        : null
                });
                _entries[key] = entry;
                _totalBytes += fetched.Data.Length;
            }
            return item;
        }
        finally
        {
            if (acquired) keyLock.Semaphore.Release();
            ReleaseLockObject(key, keyLock);
        }
    }

    private Entry? Read(string key, DateTime now)
    {
        if (!_entries.TryGetValue(key, out var entry)) return null;
        if (!_cache.TryGetValue(key, out Entry? current) || !ReferenceEquals(entry, current)
            || (entry.Item.ExpiresUtc.HasValue && now >= entry.Item.ExpiresUtc.Value + _options.BackgroundGracePeriod))
        {
            Remove(key);
            return null;
        }
        return entry;
    }

    private void Touch(Entry entry, DateTime now)
    {
        if (_options.TouchThreshold <= TimeSpan.Zero || now - entry.LastAccessUtc >= _options.TouchThreshold)
            entry.LastAccessUtc = now;
    }

    private void Remove(string key)
    {
        if (_entries.Remove(key, out var entry)) _totalBytes -= entry.Item.Data.Length;
        _cache.Remove(key);
    }

    private KeyLock AcquireLockObject(string key)
    {
        while (true)
        {
            var entry = _locks.GetOrAdd(key, static _ => new KeyLock());
            lock (entry)
            {
                if (entry.RefCount >= 0) { entry.RefCount++; return entry; }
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
    private static bool IsExpired(Entry entry, DateTime now) =>
        entry.Item.ExpiresUtc.HasValue && entry.Item.ExpiresUtc.Value <= now;
    private static string? NormalizeKey(string? key) =>
        string.IsNullOrWhiteSpace(key) || key.Trim().Length > 300 ? null : key.Trim();
    private static string? NormalizeSource(string? source) =>
        string.IsNullOrWhiteSpace(source) || source.Trim().Length > 40 ? null : source.Trim().ToLowerInvariant();
    private static string NormalizeContentType(string? contentType) =>
        string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream"
            : contentType.Trim().Length <= 100 ? contentType.Trim() : contentType.Trim()[..100];
    public void Dispose() => _cache.Dispose();
}
