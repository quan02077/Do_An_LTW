using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class WishlistServiceTests
{
    private sealed class RaceWishlistDbContext(DbContextOptions<DbContext_TuiXach> options, string dbName, bool simulateInsertRace) : DbContext_TuiXach(options)
    {
        private bool simulated;

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (!simulated && simulateInsertRace && ChangeTracker.Entries<YeuThich>().Any(e => e.State == EntityState.Added))
            {
                simulated = true;
                var added = ChangeTracker.Entries<YeuThich>().First(e => e.State == EntityState.Added).Entity;
                using var concurrent = TestDbContextFactory.Create(dbName);
                concurrent.YeuThichs.Add(new YeuThich { maKH = added.maKH, maTui = added.maTui, ngayThem = DateTime.UtcNow.AddHours(7) });
                await concurrent.SaveChangesAsync(cancellationToken);
                throw new DbUpdateException("Simulated PK duplicate on YeuThich.");
            }
            if (!simulated && !simulateInsertRace && ChangeTracker.Entries<YeuThich>().Any(e => e.State == EntityState.Deleted))
            {
                simulated = true;
                var deleted = ChangeTracker.Entries<YeuThich>().First(e => e.State == EntityState.Deleted).Entity;
                using var concurrent = TestDbContextFactory.Create(dbName);
                var existing = await concurrent.YeuThichs.FindAsync([deleted.maKH, deleted.maTui], cancellationToken);
                if (existing != null)
                {
                    concurrent.YeuThichs.Remove(existing);
                    await concurrent.SaveChangesAsync(cancellationToken);
                }
                throw new DbUpdateConcurrencyException("Simulated concurrent delete on YeuThich.");
            }
            return await base.SaveChangesAsync(cancellationToken);
        }
    }

    [Fact]
    public async Task ToggleAndCustomerIsolation()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.AddRange(new KhachHang { maKH = 1, maTK = 1 }, new KhachHang { maKH = 2, maTK = 2 });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử" });
        db.SaveChanges();
        var service = new WishlistService(db);
        Assert.True((await service.ToggleAsync(1, 1)).Value!.IsFavorite);
        Assert.Single(await service.GetListAsync(1));
        Assert.Empty(await service.GetListAsync(2));
        Assert.False(await service.IsFavoriteAsync(2, 1));
        Assert.False((await service.ToggleAsync(1, 1)).Value!.IsFavorite);
        Assert.Empty(await service.GetListAsync(1));
    }

    [Fact]
    public async Task ToggleAsync_DuplicateInsertRace_ReturnsFavoriteIdempotently()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>()
            .UseInMemoryDatabase(dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        using var db = new RaceWishlistDbContext(options, dbName, simulateInsertRace: true);
        db.Database.EnsureCreated();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1 });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử" });
        db.SaveChanges();

        var service = new WishlistService(db);
        var result = await service.ToggleAsync(1, 1);

        Assert.True(result.Success);
        Assert.True(result.Value!.IsFavorite);
        Assert.Equal(1, result.Value.Count);
    }

    [Fact]
    public async Task ToggleAsync_ConcurrentDeleteRace_ReturnsNotFavoriteIdempotently()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>()
            .UseInMemoryDatabase(dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        using var db = new RaceWishlistDbContext(options, dbName, simulateInsertRace: false);
        db.Database.EnsureCreated();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1 });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử" });
        db.YeuThichs.Add(new YeuThich { maKH = 1, maTui = 1, ngayThem = DateTime.UtcNow.AddHours(7) });
        db.SaveChanges();

        var service = new WishlistService(db);
        var result = await service.ToggleAsync(1, 1);

        Assert.True(result.Success);
        Assert.False(result.Value!.IsFavorite);
        Assert.Equal(0, result.Value.Count);
    }

    [Fact]
    public async Task GetListAsync_IncludesKhuyenMaiAndImagesForPricing()
    {
        using var db = TestDbContextFactory.Create();
        var today = DateTime.UtcNow.AddHours(7).Date;
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1 });
        db.KhuyenMais.Add(new KhuyenMai { maKM = 1, tenKM = "Sale 20%", phanTramGiam = 20, ngayBatDau = today.AddDays(-1), ngayKetThuc = today.AddDays(1), trangThai = true });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi sale", donGia = 1000000, maKM = 1 });
        db.HinhAnhTuis.AddRange(
            new HinhAnhTui { maHinhAnh = 1, maTui = 1, tenHinhAnh = "phu.png", laAnhChinh = false, thuTu = 1 },
            new HinhAnhTui { maHinhAnh = 2, maTui = 1, tenHinhAnh = "chinh.png", laAnhChinh = true, thuTu = 2 });
        db.YeuThichs.Add(new YeuThich { maKH = 1, maTui = 1, ngayThem = DateTime.UtcNow.AddHours(7) });
        db.SaveChanges();

        var service = new WishlistService(db);
        var item = Assert.Single(await service.GetListAsync(1));
        Assert.NotNull(item.TuiXach?.KhuyenMai);
        var mainImg = item.TuiXach!.HinhAnhTuis.OrderByDescending(i => i.laAnhChinh).ThenBy(i => i.thuTu).First().tenHinhAnh;
        Assert.Equal("chinh.png", mainImg);

        var price = new ProductPricingService().GetPrice(item.TuiXach);
        Assert.Equal(800000m, price.DonGiaApDung);
        Assert.Equal(200000m, price.SoTienGiam);
    }
}
