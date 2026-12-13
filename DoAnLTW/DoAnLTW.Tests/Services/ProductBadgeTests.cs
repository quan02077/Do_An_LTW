using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class ProductBadgeTests
{
    [Fact]
    public async Task BestSellerCountsOnlyRecentNonCancelledSales()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.AddRange(Enumerable.Range(1, 3).Select(i => new TuiXach
            { maTui = i, tenTui = "Túi " + i, maLoai = 1, maThuongHieu = 1, donGia = i * 500000, soLuong = 5 }));
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "Khách", sdt = "0900000000" });
        db.DonHangs.AddRange(
            new DonHang { maDH = 1, maKH = 1, ngayDat = VietnamTime.Now, trangThai = OrderStatus.HoanTat, ChiTietDonHangs = [new ChiTietDonHang { maTui = 2, soLuong = 5 }] },
            new DonHang { maDH = 2, maKH = 1, ngayDat = VietnamTime.Now, trangThai = OrderStatus.DaHuy, ChiTietDonHangs = [new ChiTietDonHang { maTui = 1, soLuong = 20 }] },
            new DonHang { maDH = 3, maKH = 1, ngayDat = VietnamTime.Now.AddDays(-40), trangThai = OrderStatus.HoanTat, ChiTietDonHangs = [new ChiTietDonHang { maTui = 3, soLuong = 20 }] });
        await db.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var ids = await new ProductBadgeService(db, cache).GetBestSellerIdsAsync();
        Assert.Equal(2, Assert.Single(ids));
    }

    [Theory]
    [InlineData("under500k", 1)]
    [InlineData("500k-1m", 2)]
    [InlineData("1m-2m", 3)]
    [InlineData("over2m", 4)]
    public async Task QuickPriceRangesUseExpectedBoundaries(string range, int expected)
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        var prices = new[] { 499999m, 500000m, 1000000m, 2000001m };
        db.TuiXachs.AddRange(prices.Select((price, i) => new TuiXach
            { maTui = i + 1, tenTui = "Túi " + i, maLoai = 1, maThuongHieu = 1, donGia = price, soLuong = 5 }));
        await db.SaveChangesAsync();
        var result = await new CatalogService(db, new ProductPricingService()).GetCatalogAsync(null, null, null, range, null);
        Assert.Equal(expected, Assert.Single(result.Products).MaTui);
    }
}
