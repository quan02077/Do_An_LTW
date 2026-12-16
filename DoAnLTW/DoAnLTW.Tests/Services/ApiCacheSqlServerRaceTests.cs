using DoAnLTW.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Tests.Services;

// Bảng SQL đã bỏ; cùng một singleton bộ nhớ vẫn phải gộp các lần tải đồng thời.
public class ApiCacheSqlServerRaceTests
{
    [Fact]
    public async Task ConcurrentCallers_ShareOneFetchAndOneMemoryEntry()
    {
        using var cache = new ApiCacheService(TimeProvider.System, Options.Create(new ApiCacheOptions()),
            NullLogger<ApiCacheService>.Instance);
        var calls = 0;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 64).Select(_ => Task.Run(() =>
            cache.GetOrFetchAsync("race", ApiCacheSources.Nominatim, TimeSpan.FromMinutes(1), async ct =>
            {
                Interlocked.Increment(ref calls);
                await release.Task.WaitAsync(ct);
                return new ApiCacheFetchResult("shared"u8.ToArray(), "text/plain");
            }))).ToArray();
        await Task.Delay(50);
        release.SetResult();
        var results = await Task.WhenAll(tasks);
        Assert.Equal(1, calls);
        Assert.All(results, item => Assert.Equal("shared"u8.ToArray(), item!.Data));
        Assert.NotNull(await cache.GetCachedAsync("race"));
        Assert.Equal(0, cache.ActiveLockCount);
    }
}
