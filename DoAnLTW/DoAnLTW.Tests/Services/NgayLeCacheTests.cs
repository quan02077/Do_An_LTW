using System.Net;
using System.Threading.Channels;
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
        var holiday = Assert.Single(await reader.GetAsync(2026), x => x.Name == "Quốc khánh");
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
            Assert.Equal(30, y2026.Count);
            Assert.Equal(new DateOnly(2026, 1, 1), y2026[0].Date);
            Assert.Contains(y2026, x => x.Date == new DateOnly(2026, 9, 2));

            var y2027 = await reader.GetAsync(2027);
            Assert.Equal(29, y2027.Count);
            Assert.Equal(new DateOnly(2027, 1, 1), y2027[0].Date);

            // Năm 2028 chưa có dữ liệu trong DB -> chỉ còn ngày thương mại.
            Assert.Equal(28, (await reader.GetAsync(2028)).Count);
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
        Assert.Contains(await readerAfter.GetAsync(2028), x => x.Name == "Quốc khánh");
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

    [Fact]
    public async Task SyncYear_DoiTenHoacDoiNgay_XoaBanGhiCuKhongConTrongApi()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new AdjustableTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

        using (var seedScope = sp.CreateScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            seedDb.NgayLes.Add(new NgayLe
            {
                Ngay = new DateOnly(2027, 1, 1),
                Ten = "Tết Dương lịch",
                Nam = 2027,
                NguonDuLieu = NgayLeSyncService.SourceName,
                CapNhatLuc = clock.UtcNow.UtcDateTime
            });
            await seedDb.SaveChangesAsync();
        }

        var payload = """
            {
              "year": 2026,
              "holidays": [
                { "date": "2026-04-30", "name": "Reunification Day", "local_name": "Ngày Giải phóng" },
                { "date": "2026-09-02", "name": "National Day", "local_name": "Quốc khánh" }
              ]
            }
            """;

        var sync = new NgayLeSyncService(
            CreateHttpFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload)
            }),
            sp.GetRequiredService<IServiceScopeFactory>(), cache, clock, NullLogger<NgayLeSyncService>.Instance);

        Assert.Equal(2, await sync.SyncYearAsync(2026));

        // Lần sync thứ hai đổi tên ngày 02/09 và thay ngày 30/04 bằng 01/05.
        payload = """
            {
              "year": 2026,
              "holidays": [
                { "date": "2026-05-01", "name": "Labour Day", "local_name": "Quốc tế Lao động" },
                { "date": "2026-09-02", "name": "National Day", "local_name": "Ngày Quốc khánh Việt Nam" }
              ]
            }
            """;
        clock.UtcNow = clock.UtcNow.AddDays(1);

        Assert.Equal(2, await sync.SyncYearAsync(2026));

        using var verifyScope = sp.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var rows2026 = await db.NgayLes.Where(x => x.Nam == 2026).OrderBy(x => x.Ngay).ToListAsync();
        Assert.Equal(2, rows2026.Count);
        Assert.Equal(new DateOnly(2026, 5, 1), rows2026[0].Ngay);
        Assert.Equal("Quốc tế Lao động", rows2026[0].Ten);
        Assert.Equal(new DateOnly(2026, 9, 2), rows2026[1].Ngay);
        Assert.Equal("Ngày Quốc khánh Việt Nam", rows2026[1].Ten);

        // Bản ghi năm khác không bị ảnh hưởng.
        var row2027 = Assert.Single(await db.NgayLes.Where(x => x.Nam == 2027).ToListAsync());
        Assert.Equal("Tết Dương lịch", row2027.Ten);
    }

    [Fact]
    public async Task ExecuteAsync_DungHostGiuaLanSyncDau_ThoatGonKhongNemLoi()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new AdjustableTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
        var firstRequestStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var httpMock = new Mock<IHttpClientFactory>();
        httpMock.Setup(f => f.CreateClient(NgayLeSyncService.HttpClientName))
            .Returns(() => new HttpClient(new AsyncStubHandler(async (_, ct) =>
            {
                firstRequestStarted.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                return new HttpResponseMessage(HttpStatusCode.OK);
            })) { BaseAddress = new Uri("https://tallyfy.com/") });

        var sync = new NgayLeSyncService(httpMock.Object, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.StartAsync(CancellationToken.None);
        await firstRequestStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Dừng host ngay khi lần đồng bộ đầu tiên còn đang chạy -> phải dừng gọn không ném OperationCanceledException.
        await sync.StopAsync(CancellationToken.None);
        Assert.NotNull(sync.ExecuteTask);
        Assert.True(sync.ExecuteTask.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task ExecuteAsync_BangCacheTrongVaLanDauLoi_ThuLaiSau5PhutThayVi24Gio()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new ManualTimerTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
        var shouldFail = true;

        var httpFactory = CreateHttpFactory(req =>
        {
            if (shouldFail)
                throw new HttpRequestException("Mất mạng lúc khởi động");

            var fileName = Path.GetFileNameWithoutExtension(req.RequestUri!.AbsolutePath);
            var year = int.Parse(fileName);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"year":{{year}},"holidays":[{"date":"{{year}}-09-02","local_name":"Quốc khánh"}]}""")
            };
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.StartAsync(CancellationToken.None);
        try
        {
            var firstTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromMinutes(5), firstTimer.DueTime);

            // Lần thử lại sau 5 phút thành công đủ 2026-2030 -> chờ tới mốc làm mới hằng ngày (còn 23 giờ 55 phút).
            shouldFail = false;
            firstTimer.Fire();

            var secondTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromDays(1) - TimeSpan.FromMinutes(5), secondTimer.DueTime);

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            var years = await db.NgayLes.Select(x => x.Nam).Distinct().OrderBy(y => y).ToListAsync();
            Assert.Equal([2026, 2027, 2028, 2029, 2030], years);
        }
        finally
        {
            await sync.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ConNamThieuTrong2026Den2030_BoQuaNamDaCoVaThuLaiSau5Phut()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new ManualTimerTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

        using (var seedScope = sp.CreateScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            seedDb.NgayLes.AddRange(
                new NgayLe { Ngay = new DateOnly(2026, 9, 2), Ten = "Quốc khánh", Nam = 2026, NguonDuLieu = NgayLeSyncService.SourceName, CapNhatLuc = clock.UtcNow.UtcDateTime },
                new NgayLe { Ngay = new DateOnly(2027, 9, 2), Ten = "Quốc khánh", Nam = 2027, NguonDuLieu = NgayLeSyncService.SourceName, CapNhatLuc = clock.UtcNow.UtcDateTime });
            await seedDb.SaveChangesAsync();
        }

        var fail2029 = true;
        var requestedYears = new List<int>();
        var httpFactory = CreateHttpFactory(req =>
        {
            var year = int.Parse(Path.GetFileNameWithoutExtension(req.RequestUri!.AbsolutePath));
            requestedYears.Add(year);
            if (year == 2029 && fail2029)
                throw new HttpRequestException("Lỗi mạng năm 2029");

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"year":{{year}},"holidays":[{"date":"{{year}}-09-02","local_name":"Quốc khánh"}]}""")
            };
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.StartAsync(CancellationToken.None);
        try
        {
            // Khởi động bỏ qua 2026-2027 (đã có), gọi 2028-2030; vì 2029 lỗi nên hẹn thử lại sau 5 phút.
            var firstTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromMinutes(5), firstTimer.DueTime);
            Assert.Equal([2028, 2029, 2030], requestedYears);

            requestedYears.Clear();
            fail2029 = false;
            firstTimer.Fire();

            // Lần thử lại chỉ gọi đúng năm còn thiếu (2029), xong đủ 2026-2030 thì chờ tới mốc hằng ngày (23 giờ 55 phút).
            var secondTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromDays(1) - TimeSpan.FromMinutes(5), secondTimer.DueTime);
            Assert.Equal([2029], requestedYears);
        }
        finally
        {
            await sync.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ExecuteAsync_DaDu2026Den2030_BoQuaLucKhoiDongVaHangNgayChiCapNhatHaiNam()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new ManualTimerTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

        using (var seedScope = sp.CreateScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            for (var year = VietnamHolidayService.MinYear; year <= VietnamHolidayService.MaxYear; year++)
            {
                seedDb.NgayLes.Add(new NgayLe
                {
                    Ngay = new DateOnly(year, 9, 2),
                    Ten = "Quốc khánh",
                    Nam = year,
                    NguonDuLieu = NgayLeSyncService.SourceName,
                    CapNhatLuc = clock.UtcNow.UtcDateTime
                });
            }
            await seedDb.SaveChangesAsync();
        }

        var requestedYears = new List<int>();
        var httpFactory = CreateHttpFactory(req =>
        {
            var year = int.Parse(Path.GetFileNameWithoutExtension(req.RequestUri!.AbsolutePath));
            requestedYears.Add(year);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"year":{{year}},"holidays":[{"date":"{{year}}-09-02","local_name":"Quốc khánh"}]}""")
            };
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.StartAsync(CancellationToken.None);
        try
        {
            // Đã đủ 2026-2030 -> không gọi mạng khi khởi động, hẹn thẳng 24 giờ.
            var dailyTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromDays(1), dailyTimer.DueTime);
            Assert.Empty(requestedYears);

            // Lần đồng bộ hằng ngày chỉ cập nhật năm hiện tại (2026) và năm kế tiếp (2027).
            dailyTimer.Fire();
            var nextDailyTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromDays(1), nextDailyTimer.DueTime);
            Assert.Equal([2026, 2027], requestedYears);
        }
        finally
        {
            await sync.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ExecuteAsync_ConNamThieu_BackoffTangDanDenTran60PhutVaDatLai5PhutKhiCoTienTrien()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var startUtc = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimerTimeProvider(startUtc);
        var allowedYears = new HashSet<int>();

        var httpFactory = CreateHttpFactory(req =>
        {
            var year = int.Parse(Path.GetFileNameWithoutExtension(req.RequestUri!.AbsolutePath));
            if (!allowedYears.Contains(year))
                throw new HttpRequestException($"API tạm lỗi cho năm {year}");

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"year":{{year}},"holidays":[{"date":"{{year}}-09-02","local_name":"Quốc khánh"}]}""")
            };
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.StartAsync(CancellationToken.None);
        try
        {
            // Liên tiếp không có tiến triển -> backoff 5 -> 10 -> 20 -> 60 -> giữ 60 phút.
            TimeSpan[] expectedBackoffs =
            [
                TimeSpan.FromMinutes(5),
                TimeSpan.FromMinutes(10),
                TimeSpan.FromMinutes(20),
                TimeSpan.FromMinutes(60),
                TimeSpan.FromMinutes(60)
            ];

            ManualTimerTimeProvider.ManualTimer? lastTimer = null;
            foreach (var expected in expectedBackoffs)
            {
                lastTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
                Assert.Equal(expected, lastTimer.DueTime);
                lastTimer.Fire();
            }

            // Có tiến triển (thêm được năm 2026, các năm khác vẫn thiếu) -> đặt lại backoff về 5 phút.
            allowedYears.Add(2026);
            var afterCapTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromMinutes(60), afterCapTimer.DueTime);
            afterCapTimer.Fire();

            var resetTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromMinutes(5), resetTimer.DueTime);

            // Lượt kế tiếp lại không có tiến triển -> tăng lên 10 phút.
            resetTimer.Fire();
            var escalatedAgainTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(TimeSpan.FromMinutes(10), escalatedAgainTimer.DueTime);

            // Nạp xong toàn bộ các năm còn lại -> chuyển sang chờ tới mốc làm mới hằng ngày (startUtc + 24h).
            allowedYears.UnionWith([2027, 2028, 2029, 2030]);
            escalatedAgainTimer.Fire();

            var dailyMilestoneTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            var expectedRemaining = (startUtc + TimeSpan.FromDays(1)) - clock.UtcNow;
            Assert.Equal(expectedRemaining, dailyMilestoneTimer.DueTime);
        }
        finally
        {
            await sync.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task ExecuteAsync_MotNamLuonTraRong_VanLamMoiNamHienTaiVaNamSauSau24Gio()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var startUtc = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimerTimeProvider(startUtc);

        var name2026 = "Quốc khánh";
        var requestedYears = new List<int>();
        var httpFactory = CreateHttpFactory(req =>
        {
            var year = int.Parse(Path.GetFileNameWithoutExtension(req.RequestUri!.AbsolutePath));
            requestedYears.Add(year);

            // Năm 2030 luôn trả rỗng.
            if (year == 2030)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"year":2030,"holidays":[]}""")
                };
            }

            var label = year == 2026 ? name2026 : "Quốc khánh";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"year":{{year}},"holidays":[{"date":"{{year}}-09-02","local_name":"{{label}}"}]}""")
            };
        });

        var sync = new NgayLeSyncService(httpFactory, sp.GetRequiredService<IServiceScopeFactory>(), cache, clock,
            NullLogger<NgayLeSyncService>.Instance);

        await sync.StartAsync(CancellationToken.None);
        try
        {
            // Lượt khởi động nạp 2026-2029 thành công, 2030 rỗng -> hẹn 5 phút.
            var timer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal([2026, 2027, 2028, 2029, 2030], requestedYears);
            Assert.Equal(TimeSpan.FromMinutes(5), timer.DueTime);

            // Tua qua các lượt backoff thử lại năm 2030 cho tới đúng mốc 24 giờ.
            var safetySteps = 0;
            while (clock.UtcNow + timer.DueTime < startUtc + TimeSpan.FromDays(1))
            {
                Assert.True(++safetySteps <= 30, "Vòng backoff vượt quá số lượt dự kiến trong 24 giờ.");
                requestedYears.Clear();
                timer.Fire();
                timer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
                Assert.Equal([2030], requestedYears);
            }

            // Timer chạm đúng mốc 24 giờ -> kích hoạt làm mới năm hiện tại (2026) và năm sau (2027).
            Assert.Equal(startUtc + TimeSpan.FromDays(1), clock.UtcNow + timer.DueTime);
            name2026 = "Ngày Quốc khánh Việt Nam";
            requestedYears.Clear();
            timer.Fire();

            var afterDailyTimer = await clock.WaitForNextTimerAsync(TimeSpan.FromSeconds(5));
            Assert.Equal([2026, 2027, 2030], requestedYears);
            // Làm mới 2026-2027 đã có sẵn không reset backoff của năm thiếu 2030 -> vẫn giữ trần 60 phút.
            Assert.Equal(TimeSpan.FromMinutes(60), afterDailyTimer.DueTime);

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            var row2026 = Assert.Single(await db.NgayLes.Where(x => x.Nam == 2026).ToListAsync());
            Assert.Equal("Ngày Quốc khánh Việt Nam", row2026.Ten);
        }
        finally
        {
            await sync.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task SyncYear_JsonThieuFieldSaiKieuNgaySaiDinhDang_BoQuaPhanTuLoiGiuPhanTuHopLe()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new AdjustableTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

        var httpFactory = CreateHttpFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {
                  "year": 2026,
                  "holidays": [
                    null,
                    123,
                    { "name": "Thiếu date" },
                    { "date": 20260101, "local_name": "Date sai kiểu số" },
                    { "date": "01/01/2026", "local_name": "Date sai định dạng" },
                    { "date": "2026-02-30", "local_name": "Ngày không tồn tại" },
                    { "date": "2026-03-08", "local_name": 456, "name": "International Women's Day" },
                    { "date": "2026-05-01", "local_name": true, "name": false },
                    { "date": "2026-09-02", "local_name": "Quốc khánh", "name": "National Day" }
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
        Assert.Equal(new DateOnly(2026, 3, 8), rows[0].Ngay);
        Assert.Equal("International Women's Day", rows[0].Ten);
        Assert.Equal(new DateOnly(2026, 9, 2), rows[1].Ngay);
        Assert.Equal("Quốc khánh", rows[1].Ten);
    }

    [Fact]
    public async Task SyncYear_JsonThieuHoacSaiKieuHolidays_GiuNguyenDuLieuCu()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var sp = CreateServiceProvider(dbName);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new AdjustableTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));

        using (var seedScope = sp.CreateScope())
        {
            var seedDb = seedScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            seedDb.NgayLes.Add(new NgayLe
            {
                Ngay = new DateOnly(2026, 9, 2),
                Ten = "Quốc khánh",
                Nam = 2026,
                NguonDuLieu = NgayLeSyncService.SourceName,
                CapNhatLuc = clock.UtcNow.UtcDateTime
            });
            await seedDb.SaveChangesAsync();
        }

        var sync = new NgayLeSyncService(
            CreateHttpFactory(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"year":2026,"holidays":"sai-kieu"}""")
            }),
            sp.GetRequiredService<IServiceScopeFactory>(), cache, clock, NullLogger<NgayLeSyncService>.Instance);

        Assert.Equal(0, await sync.SyncYearAsync(2026));

        using var verifyScope = sp.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        Assert.Equal("Quốc khánh", Assert.Single(await db.NgayLes.ToListAsync()).Ten);
    }

    private sealed class AdjustableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class ManualTimerTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private readonly Channel<ManualTimer> _timers =
            Channel.CreateUnbounded<ManualTimer>();

        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(this, callback, state, dueTime);
            _timers.Writer.TryWrite(timer);
            return timer;
        }

        public async Task<ManualTimer> WaitForNextTimerAsync(TimeSpan timeout)
        {
            using var cts = new CancellationTokenSource(timeout);
            return await _timers.Reader.ReadAsync(cts.Token);
        }

        public sealed class ManualTimer(ManualTimerTimeProvider owner, TimerCallback callback, object? state, TimeSpan dueTime) : ITimer
        {
            private int _disposed;
            public TimeSpan DueTime { get; private set; } = dueTime;

            public void Fire()
            {
                if (Volatile.Read(ref _disposed) == 0)
                {
                    if (DueTime > TimeSpan.Zero && DueTime != Timeout.InfiniteTimeSpan)
                        owner.UtcNow += DueTime;
                    callback(state);
                }
            }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                if (Volatile.Read(ref _disposed) != 0)
                    return false;
                DueTime = dueTime;
                return true;
            }

            public void Dispose() => Interlocked.Exchange(ref _disposed, 1);

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond(request));
    }

    private sealed class AsyncStubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            respond(request, ct);
    }
}
