using System.Net;
using System.Text.Json;
using DoAnLTW.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Tests.Services;

public class NgayLeCacheTests
{
    [Fact]
    public void Backoff_IncreasesThenCapsAtOneHour()
    {
        Assert.Equal(TimeSpan.FromMinutes(5), NgayLeSyncService.RetryDelay(1));
        Assert.Equal(TimeSpan.FromMinutes(10), NgayLeSyncService.RetryDelay(2));
        Assert.Equal(TimeSpan.FromMinutes(20), NgayLeSyncService.RetryDelay(3));
        Assert.Equal(TimeSpan.FromHours(1), NgayLeSyncService.RetryDelay(4));
        Assert.Equal(TimeSpan.FromHours(1), NgayLeSyncService.RetryDelay(10));
    }
    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
    {
        public int Calls;
        public readonly List<string> Paths = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            lock (Paths) Paths.Add(request.RequestUri!.AbsolutePath);
            return Task.FromResult(reply(request));
        }
    }
    private sealed class Factory(Handler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, false) { BaseAddress = new Uri("https://tallyfy.com/") };
    }
    private static HttpResponseMessage Json(int year, string items) =>
        new(HttpStatusCode.OK) { Content = new StringContent($"{{\"year\":{year},\"holidays\":[{items}]}}") };
    private static (NgayLeSyncService Sync, MemoryCache Cache, Handler Handler, Clock Clock) Harness(
        Func<HttpRequestMessage, HttpResponseMessage> reply, bool offline = false)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var handler = new Handler(reply);
        var clock = new Clock(new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));
        var sync = new NgayLeSyncService(new Factory(handler), cache, clock,
            Options.Create(new ExternalApiOptions { OfflineMode = offline }), NullLogger<NgayLeSyncService>.Instance);
        return (sync, cache, handler, clock);
    }

    [Fact]
    public async Task SyncYear_LoadsLocalNameIntoMemory()
    {
        var (sync, cache, handler, _) = Harness(_ => Json(2026, "{\"date\":\"2026-09-02\",\"local_name\":\"Quốc khánh\"}"));
        using (cache)
        {
            Assert.Equal(1, await sync.SyncYearAsync(2026));
            Assert.Equal(1, handler.Calls);
            Assert.Contains(await new VietnamHolidayService(cache).GetAsync(2026), x => x.Name == "Quốc khánh");
        }
    }

    [Fact]
    public async Task SyncYear_UsesEnglishNameWhenLocalNameEmpty()
    {
        var (sync, cache, _, _) = Harness(_ => Json(2026, "{\"date\":\"2026-01-01\",\"local_name\":\"\",\"name\":\"New Year\"}"));
        using (cache)
        {
            Assert.Equal(1, await sync.SyncYearAsync(2026));
            Assert.Contains(await new VietnamHolidayService(cache).GetAsync(2026), x => x.Name == "New Year");
        }
    }

    [Fact]
    public async Task SyncYear_InvalidItemsAreSkipped()
    {
        var items = "{\"date\":\"2026-02-30\",\"local_name\":\"Invalid\"},"
            + "{\"date\":\"2027-09-02\",\"local_name\":\"Wrong year\"},"
            + "{\"date\":\"2026-09-02\",\"local_name\":\"Quốc khánh\"}";
        var (sync, cache, _, _) = Harness(_ => Json(2026, items));
        using (cache) Assert.Equal(1, await sync.SyncYearAsync(2026));
    }

    [Fact]
    public async Task SyncYear_DeduplicatesCaseInsensitiveNames()
    {
        var items = "{\"date\":\"2026-09-02\",\"local_name\":\"Quốc khánh\"},"
            + "{\"date\":\"2026-09-02\",\"local_name\":\"quốc khánh\"}";
        var (sync, cache, _, _) = Harness(_ => Json(2026, items));
        using (cache) Assert.Equal(1, await sync.SyncYearAsync(2026));
    }

    [Fact]
    public async Task SyncYear_FailureKeepsPreviousMemoryData()
    {
        var fail = false;
        var (sync, cache, _, _) = Harness(_ => fail
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : Json(2026, "{\"date\":\"2026-09-02\",\"local_name\":\"Bản cũ\"}"));
        using (cache)
        {
            Assert.Equal(1, await sync.SyncYearAsync(2026));
            fail = true;
            Assert.Equal(0, await sync.SyncYearAsync(2026));
            Assert.Contains(await new VietnamHolidayService(cache).GetAsync(2026), x => x.Name == "Bản cũ");
        }
    }

    [Fact]
    public async Task SyncYear_EmptyResponseKeepsPreviousData()
    {
        var empty = false;
        var (sync, cache, _, _) = Harness(_ => empty ? Json(2026, "") :
            Json(2026, "{\"date\":\"2026-09-02\",\"local_name\":\"Bản cũ\"}"));
        using (cache)
        {
            await sync.SyncYearAsync(2026);
            empty = true;
            Assert.Equal(0, await sync.SyncYearAsync(2026));
            Assert.Contains(await new VietnamHolidayService(cache).GetAsync(2026), x => x.Name == "Bản cũ");
        }
    }

    [Fact]
    public async Task SyncYear_SuccessReplacesOldData()
    {
        var newer = false;
        var (sync, cache, _, _) = Harness(_ => Json(2026,
            "{\"date\":\"2026-09-02\",\"local_name\":\"" + (newer ? "Mới" : "Cũ") + "\"}"));
        using (cache)
        {
            await sync.SyncYearAsync(2026);
            newer = true;
            await sync.SyncYearAsync(2026);
            var holidays = await new VietnamHolidayService(cache).GetAsync(2026);
            Assert.Contains(holidays, x => x.Name == "Mới");
            Assert.DoesNotContain(holidays, x => x.Name == "Cũ");
        }
    }

    [Theory]
    [InlineData(2025)]
    [InlineData(2031)]
    public async Task OutOfRangeYear_DoesNotCallNetwork(int year)
    {
        var (sync, cache, handler, _) = Harness(_ => throw new Exception("Unexpected network"));
        using (cache)
        {
            Assert.Equal(0, await sync.SyncYearAsync(year));
            Assert.Empty(await new VietnamHolidayService(cache).GetAsync(year));
            Assert.Equal(0, handler.Calls);
        }
    }

    [Fact]
    public async Task OfflineMode_DoesNotCallTallyfy()
    {
        var (sync, cache, handler, _) = Harness(_ => throw new Exception("Unexpected network"), true);
        using (cache)
        {
            Assert.Equal(0, await sync.SyncYearAsync(2026));
            Assert.NotEmpty(await new VietnamHolidayService(cache).GetAsync(2026));
            Assert.Equal(0, handler.Calls);
        }
    }

    [Fact]
    public async Task CurrentAndNextYear_OnlyRequestsTwoYears()
    {
        var (sync, cache, handler, _) = Harness(r =>
        {
            var year = int.Parse(Path.GetFileNameWithoutExtension(r.RequestUri!.AbsolutePath));
            return Json(year, "{\"date\":\"" + year + "-09-02\",\"local_name\":\"Quốc khánh\"}");
        });
        using (cache)
        {
            await sync.SyncCurrentAndNextYearAsync();
            Assert.Equal(2, handler.Calls);
            Assert.Contains(handler.Paths, x => x.EndsWith("/2026.json"));
            Assert.Contains(handler.Paths, x => x.EndsWith("/2027.json"));
        }
    }

    [Fact]
    public async Task WrongResponseYear_DoesNotReplaceMemory()
    {
        var (sync, cache, _, _) = Harness(_ => Json(2027, "{\"date\":\"2027-09-02\",\"local_name\":\"Wrong\"}"));
        using (cache) Assert.Equal(0, await sync.SyncYearAsync(2026));
    }

    [Fact]
    public async Task BadJson_DoesNotReplaceMemory()
    {
        var (sync, cache, _, _) = Harness(_ => new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent("{invalid") });
        using (cache) Assert.Equal(0, await sync.SyncYearAsync(2026));
    }

    [Fact]
    public async Task Reader_MergesCommercialWithoutDuplicateImageKey()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        cache.Set(VietnamHolidayService.ApiKey(2026),
            new[] { new VietnamHoliday(new DateOnly(2026, 12, 25), "Noel") });
        var holidays = await new VietnamHolidayService(cache).GetAsync(2026);
        Assert.Single(holidays, x => x.Date == new DateOnly(2026, 12, 25)
            && BannerImageService.KeyFor(x.Name) == "giang-sinh");
    }

    [Fact]
    public async Task Snapshot_HasFiveYearsAndNoDuplicateDatesAndNames()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data/Fallback/ngay-le-2026-2030.json");
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        foreach (var year in Enumerable.Range(2026, 5))
        {
            var rows = doc.RootElement.GetProperty(year.ToString()).EnumerateArray().ToArray();
            Assert.NotEmpty(rows);
            var keys = rows.Select(x => x.GetProperty("date").GetString() + "|" + x.GetProperty("local_name").GetString()).ToArray();
            Assert.Equal(keys.Length, keys.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }
}
