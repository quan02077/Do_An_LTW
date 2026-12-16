using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace DoAnLTW.Tests.Services;

/// <summary>Các lưu ý review PR #74: đồng hồ TimeProvider, lọc ngày giờ Việt Nam, form nhập kho, view.</summary>
public class ReviewFixesTests
{
    private sealed class NullTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DoAnLTW", "DoAnLTW", "DoAnLTW.csproj"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "DoAnLTW", "DoAnLTW");
    }

    private static void Seed(DoAnLTW.Data.DbContext_TuiXach db, DateTime ngayTaoSanPham, DateTime ngayDat)
    {
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi 1", maLoai = 1, maThuongHieu = 1, donGia = 600000, soLuong = 5, NgayTao = ngayTaoSanPham });
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "Khách", sdt = "0900000000" });
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = 1, ngayDat = ngayDat, trangThai = OrderStatus.HoanTat, ChiTietDonHangs = [new ChiTietDonHang { maTui = 1, soLuong = 3 }] });
    }

    [Fact]
    public async Task BestSeller_UsesInjectedClock()
    {
        using var db = TestDbContextFactory.Create();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero));
        Seed(db, clock.UtcNow.UtcDateTime, VietnamTime.GetNow(clock).AddDays(-20));
        await db.SaveChangesAsync();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        Assert.Single(await new ProductBadgeService(db, cache, clock).GetBestSellerIdsAsync());
        // 15 ngày sau đơn rơi khỏi cửa sổ 30 ngày (cache mới để không dùng kết quả cũ)
        clock.Advance(TimeSpan.FromDays(15));
        using var cache2 = new MemoryCache(new MemoryCacheOptions());
        Assert.Empty(await new ProductBadgeService(db, cache2, clock).GetBestSellerIdsAsync());
    }

    [Fact]
    public async Task NewBadge_UsesInjectedClock()
    {
        using var db = TestDbContextFactory.Create();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero));
        Seed(db, clock.UtcNow.UtcDateTime.AddDays(-10), clock.UtcNow.UtcDateTime);
        await db.SaveChangesAsync();
        var service = new CatalogService(db, new ProductPricingService(), clock);
        Assert.True((await service.GetCatalogAsync(null, null, null, null, null)).Products.Single().IsNew);
        clock.Advance(TimeSpan.FromDays(5)); // sản phẩm đã 15 ngày tuổi
        Assert.False((await service.GetCatalogAsync(null, null, null, null, null)).Products.Single().IsNew);
        Assert.False((await service.GetDetailAsync(1))!.IsNew);
    }

    [Fact]
    public void InventoryDateFilter_ConvertsVietnamDatesToUtc()
    {
        var rows = new[]
        {
            new LichSuTonKho { Id = 1, TaoLuc = new DateTime(2026, 12, 12, 16, 59, 0, DateTimeKind.Utc) }, // 23:59 12/12 giờ VN
            new LichSuTonKho { Id = 2, TaoLuc = new DateTime(2026, 12, 12, 17, 1, 0, DateTimeKind.Utc) },  // 00:01 13/12 giờ VN
            new LichSuTonKho { Id = 3, TaoLuc = new DateTime(2026, 12, 13, 16, 59, 0, DateTimeKind.Utc) }, // 23:59 13/12 giờ VN
            new LichSuTonKho { Id = 4, TaoLuc = new DateTime(2026, 12, 13, 17, 1, 0, DateTimeKind.Utc) },  // 00:01 14/12 giờ VN
        }.AsQueryable();
        var ids = InventoryService.ApplyDateRange(rows, new DateTime(2026, 12, 13), new DateTime(2026, 12, 13)).Select(x => x.Id).ToArray();
        Assert.Equal([2, 3], ids);
    }

    [Fact]
    public async Task Receive_InvalidForm_ReturnsViewWithFriendlyError_NotBadRequest()
    {
        using var db = TestDbContextFactory.Create();
        var http = new DefaultHttpContext();
        var controller = new InventoryController(new InventoryService(db))
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new NullTempData())
        };
        var result = await controller.Receive(new ReceiptInput { RequestKey = "k1", Lines = [] }, default);
        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Receive", view.ViewName);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(controller.ModelState[string.Empty]!.Errors, e => e.ErrorMessage.Contains("Chọn ít nhất một sản phẩm"));
    }

    [Fact]
    public async Task Receive_ValidTwiceWithSameKey_OnlyAddsStockOnce()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi 1", maLoai = 1, maThuongHieu = 1, donGia = 1000, soLuong = 5 });
        await db.SaveChangesAsync();
        var http = new DefaultHttpContext();
        var controller = new InventoryController(new InventoryService(db))
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new NullTempData())
        };
        ReceiptInput Input() => new() { RequestKey = "dup-key", Lines = [new() { ProductId = 1, Quantity = 4 }] };
        Assert.IsType<RedirectToActionResult>(await controller.Receive(Input(), default));
        Assert.IsType<RedirectToActionResult>(await controller.Receive(Input(), default));
        Assert.Equal(9, db.TuiXachs.Single().soLuong);
    }

    [Fact]
    public void Views_NoDuplicatePrintButton_AndFiltersKept()
    {
        var root = Root();
        var card = File.ReadAllText(Path.Combine(root, "Views", "Shared", "_OrderCard.cshtml"));
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(card, "asp-action=\"PrintSlip\"").Count);
        var catalog = File.ReadAllText(Path.Combine(root, "Views", "Catalog", "Index.cshtml"));
        var clear = catalog.Substring(0, catalog.IndexOf("Bỏ chọn khoảng giá", StringComparison.Ordinal));
        clear = clear.Substring(clear.LastIndexOf("Url.Action", StringComparison.Ordinal));
        Assert.Contains("occasion = Model.SelectedOccasion", clear);
        var inv = File.ReadAllText(Path.Combine(root, "Areas", "Admin", "Views", "Inventory", "Index.cshtml"));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(inv, "asp-route-from=\"@q\\[\"from\"\\]\" asp-route-to=\"@q\\[\"to\"\\]\" asp-route-page").Count);
    }
}
