using System.Text;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Tests.Services;

public class ApiCacheServiceTests
{
    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => Now;
        public void Advance(TimeSpan delta) => Now += delta;
    }

    private static (ServiceProvider Provider, ApiCacheService Service, MutableTimeProvider Clock) CreateHarness(
        Action<ApiCacheOptions>? configure = null)
    {
        var dbName = "ApiCacheTest_" + Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
        var provider = services.BuildServiceProvider();

        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero));
        var opts = new ApiCacheOptions();
        configure?.Invoke(opts);

        var service = new ApiCacheService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            clock,
            Options.Create(opts),
            NullLogger<ApiCacheService>.Instance);

        return (provider, service, clock);
    }

    [Fact]
    public async Task GetOrFetch_MissThenHit_CallsFetcherOnce()
    {
        using var harness = CreateHarness().Provider;
        var (provider, service, _) = CreateHarness();
        using var _p = provider;

        var calls = 0;
        var first = await service.GetOrFetchAsync("k:1", ApiCacheSources.Nominatim, TimeSpan.FromMinutes(10),
            _ =>
            {
                Interlocked.Increment(ref calls);
                return Task.FromResult<ApiCacheFetchResult?>(new("hello"u8.ToArray(), "text/plain"));
            });

        var second = await service.GetOrFetchAsync("k:1", ApiCacheSources.Nominatim, TimeSpan.FromMinutes(10),
            _ =>
            {
                Interlocked.Increment(ref calls);
                return Task.FromResult<ApiCacheFetchResult?>(new("world"u8.ToArray(), "text/plain"));
            });

        Assert.Equal(1, calls);
        Assert.NotNull(first);
        Assert.False(first.FromCache);
        Assert.False(first.IsStale);
        Assert.Equal("hello", Encoding.UTF8.GetString(first.Data));

        Assert.NotNull(second);
        Assert.True(second.FromCache);
        Assert.False(second.IsStale);
        Assert.Equal("hello", Encoding.UTF8.GetString(second.Data));
    }

    [Fact]
    public async Task GetOrFetch_Expired_RefetchesAndUpdatesEntry()
    {
        var (provider, service, clock) = CreateHarness();
        using var _p = provider;

        var calls = 0;
        await service.GetOrFetchAsync("k:exp", ApiCacheSources.Llm, TimeSpan.FromMinutes(5), _ =>
        {
            calls++;
            return Task.FromResult<ApiCacheFetchResult?>(new("v1"u8.ToArray(), "text/plain"));
        });

        clock.Advance(TimeSpan.FromMinutes(6));

        var refreshed = await service.GetOrFetchAsync("k:exp", ApiCacheSources.Llm, TimeSpan.FromMinutes(5), _ =>
        {
            calls++;
            return Task.FromResult<ApiCacheFetchResult?>(new("v2"u8.ToArray(), "text/plain"));
        });

        Assert.Equal(2, calls);
        Assert.NotNull(refreshed);
        Assert.False(refreshed.FromCache);
        Assert.Equal("v2", Encoding.UTF8.GetString(refreshed.Data));
    }

    [Fact]
    public async Task GetOrFetch_StaleWhileError_ReturnsExpiredDataWhenFetcherThrows()
    {
        var (provider, service, clock) = CreateHarness();
        using var _p = provider;

        await service.GetOrFetchAsync("k:stale", ApiCacheSources.OsmTile, TimeSpan.FromMinutes(1), _ =>
            Task.FromResult<ApiCacheFetchResult?>(new("old-tile"u8.ToArray(), "image/png")));

        clock.Advance(TimeSpan.FromHours(1));

        var fallback = await service.GetOrFetchAsync("k:stale", ApiCacheSources.OsmTile, TimeSpan.FromMinutes(1), _ =>
            throw new HttpRequestException("Network unreachable"));

        Assert.NotNull(fallback);
        Assert.True(fallback.FromCache);
        Assert.True(fallback.IsStale);
        Assert.Equal("old-tile", Encoding.UTF8.GetString(fallback.Data));
    }

    [Fact]
    public async Task GetOrFetch_FetcherThrowsWithNoCache_ReturnsNull()
    {
        var (provider, service, _) = CreateHarness();
        using var _p = provider;

        var result = await service.GetOrFetchAsync("k:missing", ApiCacheSources.Nominatim, TimeSpan.FromMinutes(10), _ =>
            throw new HttpRequestException("Offline"));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetOrFetch_SingleFlight_ConcurrentCallersInvokeFetcherOnce()
    {
        var (provider, service, _) = CreateHarness();
        using var _p = provider;

        var calls = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(() =>
            service.GetOrFetchAsync("k:race", ApiCacheSources.OsmTile, TimeSpan.FromMinutes(30), async ct =>
            {
                Interlocked.Increment(ref calls);
                await gate.Task.WaitAsync(ct);
                return new ApiCacheFetchResult("shared-payload"u8.ToArray(), "image/png");
            }))).ToArray();

        await Task.Delay(50);
        gate.SetResult();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, calls);
        Assert.All(results, r =>
        {
            Assert.NotNull(r);
            Assert.Equal("shared-payload", Encoding.UTF8.GetString(r!.Data));
        });
        Assert.Equal(1, results.Count(r => !r!.FromCache));
        Assert.Equal(19, results.Count(r => r!.FromCache));
    }

    [Fact]
    public async Task GetOrFetch_OversizedEntry_IsNotStoredInDatabase()
    {
        var (provider, service, _) = CreateHarness(o => o.MaxEntryBytes = 64);
        using var _p = provider;

        var big = new byte[128];
        Array.Fill(big, (byte)0x42);

        var res = await service.GetOrFetchAsync("k:big", ApiCacheSources.OsmTile, TimeSpan.FromMinutes(10), _ =>
            Task.FromResult<ApiCacheFetchResult?>(new(big, "image/png")));

        Assert.NotNull(res);
        Assert.Equal(128, res.Data.Length);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        Assert.Equal(0, await db.ApiCaches.CountAsync());
    }

    [Fact]
    public async Task GetOrFetch_ExceedingSourceQuota_EvictsOldestAccessedEntries()
    {
        var (provider, service, clock) = CreateHarness(o =>
        {
            o.MaxEntryBytes = 1024;
            o.TouchThreshold = TimeSpan.Zero;
            o.MaxBytesPerSource[ApiCacheSources.OsmTile] = 250;
        });
        using var _p = provider;

        var chunk = new byte[100];
        await service.GetOrFetchAsync("tile:1", ApiCacheSources.OsmTile, TimeSpan.FromHours(1),
            _ => Task.FromResult<ApiCacheFetchResult?>(new(chunk, "image/png")));
        clock.Advance(TimeSpan.FromMinutes(1));

        await service.GetOrFetchAsync("tile:2", ApiCacheSources.OsmTile, TimeSpan.FromHours(1),
            _ => Task.FromResult<ApiCacheFetchResult?>(new(chunk, "image/png")));
        clock.Advance(TimeSpan.FromMinutes(1));

        // Touch tile:1 so tile:2 becomes the least recently used
        await service.GetCachedAsync("tile:1");
        clock.Advance(TimeSpan.FromMinutes(1));

        // Adding tile:3 pushes total to 300 > 250 -> should evict tile:2 (LRU)
        await service.GetOrFetchAsync("tile:3", ApiCacheSources.OsmTile, TimeSpan.FromHours(1),
            _ => Task.FromResult<ApiCacheFetchResult?>(new(chunk, "image/png")));

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var keys = await db.ApiCaches.Select(x => x.Khoa).OrderBy(x => x).ToListAsync();
        Assert.Equal(["tile:1", "tile:3"], keys);
    }

    [Fact]
    public async Task CleanupExpiredAsync_DeletesExpiredOnly_KeepsValidAndPermanent()
    {
        var (provider, service, clock) = CreateHarness();
        using var _p = provider;

        await service.GetOrFetchAsync("k:expired", ApiCacheSources.Llm, TimeSpan.FromMinutes(10),
            _ => Task.FromResult<ApiCacheFetchResult?>(new("1"u8.ToArray(), "text/plain")));
        await service.GetOrFetchAsync("k:valid", ApiCacheSources.Llm, TimeSpan.FromHours(2),
            _ => Task.FromResult<ApiCacheFetchResult?>(new("2"u8.ToArray(), "text/plain")));
        await service.GetOrFetchAsync("k:perm", ApiCacheSources.VietQr, null,
            _ => Task.FromResult<ApiCacheFetchResult?>(new("3"u8.ToArray(), "image/png")));

        clock.Advance(TimeSpan.FromMinutes(30));

        var deleted = await service.CleanupExpiredAsync();
        Assert.Equal(1, deleted);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var remaining = await db.ApiCaches.Select(x => x.Khoa).OrderBy(x => x).ToListAsync();
        Assert.Equal(["k:perm", "k:valid"], remaining);
    }

    [Fact]
    public async Task GetOrFetch_CanceledWhileWaitingForSemaphore_ReleasesRefCountWithoutLeak()
    {
        var (provider, service, _) = CreateHarness();
        using var _p = provider;

        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var firstTask = Task.Run(() => service.GetOrFetchAsync("k:cancel", ApiCacheSources.OsmTile, TimeSpan.FromMinutes(10), async ct =>
        {
            entered.SetResult();
            await release.Task.WaitAsync(ct);
            return new ApiCacheFetchResult("ok"u8.ToArray(), "image/png");
        }));

        await entered.Task;

        using var cts = new CancellationTokenSource();
        var waiterTask = Task.Run(() => service.GetOrFetchAsync("k:cancel", ApiCacheSources.OsmTile, TimeSpan.FromMinutes(10),
            _ => Task.FromResult<ApiCacheFetchResult?>(new("never"u8.ToArray(), "image/png")), cts.Token));

        await Task.Delay(50);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiterTask);

        release.SetResult();
        var firstResult = await firstTask;
        Assert.NotNull(firstResult);
        Assert.Equal(0, service.ActiveLockCount);
    }
}
