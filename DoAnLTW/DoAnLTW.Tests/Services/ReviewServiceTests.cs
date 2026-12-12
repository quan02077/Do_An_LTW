using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class ReviewServiceTests : IDisposable
{
    public ReviewServiceTests()
    {
        ReviewService.ResetRateLimit();
    }

    public void Dispose()
    {
        ReviewService.ResetRateLimit();
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private long _utcTicks = utcNow.UtcTicks;

        public override DateTimeOffset GetUtcNow() => new(Volatile.Read(ref _utcTicks), TimeSpan.Zero);

        public void Advance(TimeSpan delta) => Interlocked.Add(ref _utcTicks, delta.Ticks);
    }

    private static void Seed(DbContext_TuiXach db, string status, int maKH = 1)
    {
        db.KhachHangs.AddRange(new KhachHang { maKH = maKH, maTK = maKH, hoTen = "Nguyễn Văn An" }, new KhachHang { maKH = maKH + 1, maTK = maKH + 1, hoTen = "Trần Bình" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử", maLoai = 1, maThuongHieu = 1 });
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = maKH, trangThai = status });
        db.ChiTietDonHangs.Add(new ChiTietDonHang { maDH = 1, maTui = 1, soLuong = 1 });
        db.SaveChanges();
    }

    private sealed class DuplicateInsertReviewDbContext(DbContextOptions<DbContext_TuiXach> options, string dbName) : DbContext_TuiXach(options)
    {
        private bool simulated;

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (!simulated && ChangeTracker.Entries<DanhGia>().Any(e => e.State == EntityState.Added))
            {
                simulated = true;
                var added = ChangeTracker.Entries<DanhGia>().First(e => e.State == EntityState.Added).Entity;
                using var concurrent = TestDbContextFactory.Create(dbName);
                concurrent.DanhGias.Add(new DanhGia { maKH = added.maKH, maTui = added.maTui, soSao = 5, noiDung = "Bản ghi song song", ngayTao = DateTime.UtcNow.AddHours(7) });
                await concurrent.SaveChangesAsync(cancellationToken);
                throw new DbUpdateException("Simulated unique index violation on (maKH, maTui).");
            }
            return await base.SaveChangesAsync(cancellationToken);
        }
    }

    [Theory]
    [InlineData(OrderStatus.ChoDuyet, false)]
    [InlineData(OrderStatus.DaHuy, false)]
    [InlineData(OrderStatus.HoanTat, true)]
    public async Task OnlyCompletedPurchaseCanReview(string status, bool allowed)
    {
        using var db = TestDbContextFactory.Create(); Seed(db, status, maKH: 10);
        var service = new ReviewService(db);
        Assert.Equal(allowed, (await service.UpsertAsync(10, 1, 5, "Tốt")).Success);
        Assert.False((await service.UpsertAsync(11, 1, 5, "Tốt")).Success);
    }

    [Fact]
    public async Task UpdateValidationOwnershipAndSummary()
    {
        using var db = TestDbContextFactory.Create(); Seed(db, OrderStatus.HoanTat, maKH: 20);
        var service = new ReviewService(db);
        Assert.False((await service.UpsertAsync(20, 1, 0, null)).Success);
        Assert.False((await service.UpsertAsync(20, 1, 6, null)).Success);
        Assert.False((await service.UpsertAsync(20, 1, 5, new string('x', 1001))).Success);
        Assert.True((await service.UpsertAsync(20, 1, 5, "<b>Hay</b>")).Success);
        Assert.True((await service.UpsertAsync(20, 1, 3, "Ổn")).Success);
        Assert.Single(db.DanhGias);
        Assert.False((await service.DeleteAsync(21, db.DanhGias.Single().maDG)).Success);
        var summary = await service.GetSummaryAsync(1);
        Assert.Equal(3, summary.Average);
        Assert.Equal(1, summary.Distribution[2]);
        Assert.Equal("Nguyễn Văn A***", (await service.GetPageAsync(1, 1)).Items.Single().Name);
    }

    [Fact]
    public async Task UpsertAsync_DuplicateKeyRace_UpdatesExistingInsteadOfThrowing()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>()
            .UseInMemoryDatabase(dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        using var db = new DuplicateInsertReviewDbContext(options, dbName);
        db.Database.EnsureCreated();
        Seed(db, OrderStatus.HoanTat, maKH: 30);

        var service = new ReviewService(db);
        var result = await service.UpsertAsync(30, 1, 4, "Cập nhật sau trùng khóa");

        Assert.True(result.Success);
        var saved = Assert.Single(db.DanhGias.AsNoTracking());
        Assert.Equal(4, saved.soSao);
        Assert.Equal("Cập nhật sau trùng khóa", saved.noiDung);
    }

    [Fact]
    public async Task GetPageAsync_ClampsOutOfRangePage_AndOrdersDeterministicallyByMaDG()
    {
        using var db = TestDbContextFactory.Create();
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử", maLoai = 1, maThuongHieu = 1 });
        var sameTime = new DateTime(2026, 12, 10, 10, 0, 0);
        for (var i = 1; i <= 7; i++)
        {
            db.KhachHangs.Add(new KhachHang { maKH = i, maTK = i, hoTen = $"Khách {i}" });
            db.DanhGias.Add(new DanhGia { maDG = i, maKH = i, maTui = 1, soSao = 5, noiDung = $"Đánh giá {i}", ngayTao = sameTime });
        }
        db.SaveChanges();

        var service = new ReviewService(db);
        var pageHigh = await service.GetPageAsync(1, 999, pageSize: 5);
        Assert.Equal(2, pageHigh.Page);
        Assert.Equal(2, pageHigh.TotalPages);
        Assert.Equal(new[] { 2, 1 }, pageHigh.Items.Select(x => x.Id).ToArray());

        var pageLow = await service.GetPageAsync(1, 0, pageSize: 5);
        Assert.Equal(1, pageLow.Page);
        Assert.Equal(2, pageLow.TotalPages);
        Assert.Equal(new[] { 7, 6, 5, 4, 3 }, pageLow.Items.Select(x => x.Id).ToArray());
    }

    private static void SeedCompletedCustomers(DbContext_TuiXach db, params int[] customerIds)
    {
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử", maLoai = 1, maThuongHieu = 1 });
        var orderId = 1;
        foreach (var maKH in customerIds)
        {
            db.KhachHangs.Add(new KhachHang { maKH = maKH, maTK = maKH, hoTen = $"Khách {maKH}" });
            db.DonHangs.Add(new DonHang { maDH = orderId, maKH = maKH, trangThai = OrderStatus.HoanTat });
            db.ChiTietDonHangs.Add(new ChiTietDonHang { maDH = orderId, maTui = 1, soLuong = 1 });
            orderId++;
        }
        db.SaveChanges();
    }

    [Fact]
    public async Task UpsertAsync_RateLimit_AllowsFiveThenBlocksSixth()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        using var db = TestDbContextFactory.Create();
        SeedCompletedCustomers(db, 100);
        var service = new ReviewService(db, clock);

        for (var i = 1; i <= 5; i++)
            Assert.True((await service.UpsertAsync(100, 1, 5, $"Lần {i}")).Success);

        var sixth = await service.UpsertAsync(100, 1, 5, "Lần 6");
        Assert.False(sixth.Success);
        Assert.Equal("Bạn thao tác quá nhanh, vui lòng thử lại sau một phút.", sixth.Error);
    }

    [Fact]
    public async Task UpsertAsync_RateLimit_AllowsAgainAfter61Seconds()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        using var db = TestDbContextFactory.Create();
        SeedCompletedCustomers(db, 101);
        var service = new ReviewService(db, clock);

        for (var i = 1; i <= 5; i++)
            Assert.True((await service.UpsertAsync(101, 1, 5, $"Lần {i}")).Success);

        Assert.False((await service.UpsertAsync(101, 1, 5, "Bị chặn")).Success);

        clock.Advance(TimeSpan.FromSeconds(61));
        var afterWindow = await service.UpsertAsync(101, 1, 4, "Sau 61 giây");
        Assert.True(afterWindow.Success);
    }

    [Fact]
    public async Task UpsertAsync_RateLimit_CleansUpExpiredCustomerKeys()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        var customerIds = Enumerable.Range(201, 11).ToArray();
        using var db = TestDbContextFactory.Create();
        SeedCompletedCustomers(db, customerIds);
        var service = new ReviewService(db, clock);

        foreach (var maKH in customerIds.Take(10))
            Assert.True((await service.UpsertAsync(maKH, 1, 5, $"Khách {maKH}")).Success);

        Assert.Equal(10, ReviewService.TrackedCustomerCount);

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.True((await service.UpsertAsync(customerIds[^1], 1, 5, "Khách mới")).Success);
        Assert.Equal(1, ReviewService.TrackedCustomerCount);

        clock.Advance(TimeSpan.FromMinutes(2));
        ReviewService.SweepExpired(clock.GetUtcNow());
        Assert.Equal(0, ReviewService.TrackedCustomerCount);
    }

    [Fact]
    public async Task UpsertAsync_RateLimit_IsolatesDifferentCustomers()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        using var db = TestDbContextFactory.Create();
        SeedCompletedCustomers(db, 301, 302);
        var service = new ReviewService(db, clock);

        for (var i = 1; i <= 5; i++)
            Assert.True((await service.UpsertAsync(301, 1, 5, $"A-{i}")).Success);

        Assert.False((await service.UpsertAsync(301, 1, 5, "A-6")).Success);

        for (var i = 1; i <= 5; i++)
            Assert.True((await service.UpsertAsync(302, 1, 4, $"B-{i}")).Success);

        Assert.False((await service.UpsertAsync(302, 1, 4, "B-6")).Success);
    }

    [Fact]
    public async Task UpsertAsync_RateLimit_ConcurrentCallsForSameCustomer_NeverExceedFive()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var tasks = Enumerable.Range(0, 20).Select(async i =>
        {
            using var db = TestDbContextFactory.Create();
            SeedCompletedCustomers(db, 401);
            var service = new ReviewService(db, clock);
            await startGate.Task;
            return await service.UpsertAsync(401, 1, 5, $"Song song {i}");
        }).ToArray();

        startGate.SetResult();
        var results = await Task.WhenAll(tasks);

        Assert.Equal(5, results.Count(r => r.Success));
        Assert.Equal(15, results.Count(r => !r.Success && r.Error == "Bạn thao tác quá nhanh, vui lòng thử lại sau một phút."));
    }

    [Fact]
    public async Task UpsertAsync_RateLimit_ConcurrentSweepAndUpsert_PreservesLimit()
    {
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        using (var initDb = TestDbContextFactory.Create())
        {
            SeedCompletedCustomers(initDb, 501);
            Assert.True((await new ReviewService(initDb, clock).UpsertAsync(501, 1, 5, "Cũ")).Success);
        }

        clock.Advance(TimeSpan.FromMinutes(2));
        var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var sweepTask = Task.Run(async () =>
        {
            await startGate.Task;
            ReviewService.SweepExpired(clock.GetUtcNow());
        });

        var upsertTasks = Enumerable.Range(0, 10).Select(async i =>
        {
            using var db = TestDbContextFactory.Create();
            SeedCompletedCustomers(db, 501);
            var service = new ReviewService(db, clock);
            await startGate.Task;
            return await service.UpsertAsync(501, 1, 5, $"Mới {i}");
        }).ToArray();

        startGate.SetResult();
        await sweepTask;
        var results = await Task.WhenAll(upsertTasks);

        Assert.Equal(5, results.Count(r => r.Success));
        Assert.Equal(5, results.Count(r => !r.Success));
        Assert.Equal(1, ReviewService.TrackedCustomerCount);
    }
}
