using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class ReviewServiceTests
{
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
}
