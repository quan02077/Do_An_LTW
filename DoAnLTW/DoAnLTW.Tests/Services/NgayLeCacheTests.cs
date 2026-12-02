using System.Net;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class NgayLeCacheTests
{
    private static ServiceProvider CreateServiceProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
        return services.BuildServiceProvider();
    }

    private static IHttpClientFactory CreateHttpFactory(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var mock = new Mock<IHttpClientFactory>();
        mock.Setup(f => f.CreateClient(NgayLeSyncService.HttpClientName))
            .Returns(() => new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("https://tallyfy.com/") });
        return mock.Object;
    }

    [Fact]
    public async Task SyncYear_ThemMoiNgayLeXuongCsdl()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var now = new DateTimeOffset(2026, 6, 15, 8, 30, 0, TimeSpan.Zero);
        var clock = new AdjustableTimeProvider(now);

        var httpFactory = CreateHttpFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {
                  "year": 2026,
                  "holidays": [
                    { "date": "2026-09-02", "name": "National Day", "local_name": "Quốc khánh" },
                    { "date": "2026-01-01", "name": "New Year's Day", "local_name": "" },
                    { "date": "2027-01-01", "name": "Sai năm", "local_name": "Sai năm" }
                  ]
                }
                """)
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        var synced = await sync.SyncYearAsync(2026);
        Assert.Equal(2, synced);

        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var rows = await db.NgayLes.OrderBy(x => x.Ngay).ToListAsync();

        Assert.Equal(2, rows.Count);
        Assert.Equal(new DateOnly(2026, 1, 1), rows[0].Ngay);
        Assert.Equal("New Year's Day", rows[0].Ten);
        Assert.Equal(2026, rows[0].Nam);
        Assert.Equal(NgayLeSyncService.SourceName, rows[0].NguonDuLieu);
        Assert.Equal(now.UtcDateTime, rows[0].CapNhatLuc);

        Assert.Equal(new DateOnly(2026, 9, 2), rows[1].Ngay);
        Assert.Equal("Quốc khánh", rows[1].Ten);
    }

    [Fact]
    public async Task SyncYear_LapLaiKhongNhanDoiBanGhi()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var t1 = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var t2 = t1.AddDays(1);
        var clock = new AdjustableTimeProvider(t1);

        var httpFactory = CreateHttpFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {
                  "year": 2026,
                  "holidays": [
                    { "date": "2026-04-30", "name": "Reunification Day", "local_name": "Ngày Giải phóng miền Nam" },
                    { "date": "2026-04-30", "name": "Reunification Day", "local_name": "ngày giải phóng miền nam" },
                    { "date": "2026-05-01", "name": "Labour Day", "local_name": "Quốc tế Lao động" }
                  ]
                }
                """)
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.SyncYearAsync(2026);
        clock.UtcNow = t2;
        await sync.SyncYearAsync(2026);

        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var rows = await db.NgayLes.OrderBy(x => x.Ngay).ToListAsync();

        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.Equal(t2.UtcDateTime, row.CapNhatLuc));
    }

    [Fact]
    public async Task SyncYear_ApiLoiHoacRong_GiuNguyenDuLieuCuTrongCsdl()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var seededAt = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);

        using (var seedScope = sp.CreateScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            seedDb.NgayLes.Add(new NgayLe
            {
                Ngay = new DateOnly(2026, 9, 2),
                Ten = "Quốc khánh",
                Nam = 2026,
                NguonDuLieu = "Tallyfy",
                CapNhatLuc = seededAt
            });
            await seedDb.SaveChangesAsync();
        }

        var clock = new AdjustableTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

        // Trường hợp 1: mất mạng (ném HttpRequestException)
        var networkErrorSync = new NgayLeSyncService(
            CreateHttpFactory(_ => throw new HttpRequestException("Mất kết nối mạng")),
            sp.GetRequiredService<IServiceScopeFactory>(), cache, clock, NullLogger<NgayLeSyncService>.Instance);
        Assert.Equal(0, await networkErrorSync.SyncYearAsync(2026));

        // Trường hợp 2: API trả danh sách rỗng
        var emptySync = new NgayLeSyncService(
            CreateHttpFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"year":2026,"holidays":[]}""")
            }),
            sp.GetRequiredService<IServiceScopeFactory>(), cache, clock, NullLogger<NgayLeSyncService>.Instance);
        Assert.Equal(0, await emptySync.SyncYearAsync(2026));

        // Dữ liệu cũ trong DB vẫn nguyên vẹn
        using var verifyScope = sp.CreateScope();
        var reader = new VietnamHolidayService(verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>(), cache);
        var holiday = Assert.Single(await reader.GetAsync(2026));
        Assert.Equal(new DateOnly(2026, 9, 2), holiday.Date);
        Assert.Equal("Quốc khánh", holiday.Name);
    }

    [Fact]
    public async Task GetAsync_DocDungTheoNamVaLamMoiSauKhiDongBo()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());

        using (var seedScope = sp.CreateScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            seedDb.NgayLes.AddRange(
                new NgayLe { Ngay = new DateOnly(2026, 9, 2), Ten = "Quốc khánh", Nam = 2026, NguonDuLieu = "Tallyfy", CapNhatLuc = DateTime.UtcNow },
                new NgayLe { Ngay = new DateOnly(2026, 1, 1), Ten = "Tết Dương lịch", Nam = 2026, NguonDuLieu = "Tallyfy", CapNhatLuc = DateTime.UtcNow },
                new NgayLe { Ngay = new DateOnly(2027, 1, 1), Ten = "Tết Dương lịch", Nam = 2027, NguonDuLieu = "Tallyfy", CapNhatLuc = DateTime.UtcNow });
            await seedDb.SaveChangesAsync();
        }

        using (var readScope = sp.CreateScope())
        {
            var reader = new VietnamHolidayService(readScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>(), cache);
            var y2026 = await reader.GetAsync(2026);
            Assert.Equal(2, y2026.Count);
            Assert.Equal(new DateOnly(2026, 1, 1), y2026[0].Date);
            Assert.Equal(new DateOnly(2026, 9, 2), y2026[1].Date);

            var y2027 = await reader.GetAsync(2027);
            Assert.Single(y2027);
            Assert.Equal(new DateOnly(2027, 1, 1), y2027[0].Date);

            // Năm 2028 chưa có dữ liệu trong DB -> trả rỗng
            Assert.Empty(await reader.GetAsync(2028));
        }

        // Khi tác vụ nền đồng bộ năm 2028 xong, cache RAM được xóa để lần đọc tiếp thấy dữ liệu mới ngay
        var sync = new NgayLeSyncService(
            CreateHttpFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"year":2028,"holidays":[{"date":"2028-09-02","name":"National Day","local_name":"Quốc khánh"}]}""")
            }),
            sp.GetRequiredService<IServiceScopeFactory>(), cache,
            new AdjustableTimeProvider(new DateTimeOffset(2028, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            NullLogger<NgayLeSyncService>.Instance);

        await sync.SyncYearAsync(2028);

        using var afterScope = sp.CreateScope();
        var readerAfter = new VietnamHolidayService(afterScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>(), cache);
        Assert.Equal("Quốc khánh", Assert.Single(await readerAfter.GetAsync(2028)).Name);
    }

    [Theory]
    [InlineData(2025)]
    [InlineData(2031)]
    [InlineData(1999)]
    public async Task NamNgoaiPhamVi2026Den2030_TraRongKhongGoiMang(int year)
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var called = 0;

        var httpFactory = CreateHttpFactory(_ =>
        {
            called++;
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache,
            new AdjustableTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            NullLogger<NgayLeSyncService>.Instance);

        Assert.Equal(0, await sync.SyncYearAsync(year));
        Assert.Equal(0, called);

        using var scope = sp.CreateScope();
        var reader = new VietnamHolidayService(scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>(), cache);
        Assert.Empty(await reader.GetAsync(year));
    }

    [Fact]
    public async Task SyncCurrentAndNextYear_ChiGoiCacNamTrongPhamVi()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var requestedUris = new List<string>();

        var httpFactory = CreateHttpFactory(req =>
        {
            requestedUris.Add(req.RequestUri!.AbsolutePath);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"year":2030,"holidays":[{"date":"2030-01-01","name":"New Year","local_name":"Tết Dương lịch"}]}""")
            };
        });

        // Năm hiện tại là 2030 -> chỉ đồng bộ 2030, năm kế tiếp 2031 ngoài phạm vi nên không gọi mạng
        var clock = new AdjustableTimeProvider(new DateTimeOffset(2030, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.SyncCurrentAndNextYearAsync();

        var uri = Assert.Single(requestedUris);
        Assert.EndsWith("/national-holidays/api/VN/2030.json", uri);
    }

    private sealed class AdjustableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond(request));
    }
}
