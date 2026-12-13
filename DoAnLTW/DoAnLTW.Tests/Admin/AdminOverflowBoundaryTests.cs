using System.ComponentModel.DataAnnotations;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Admin;

// Các ca biên số/ngày cực lớn từng làm trang Admin trả 500 khi chạy trên app thật.
public class AdminOverflowBoundaryTests
{
    private const decimal Huge = 99999999999999999999m;

    private static bool Valid(object model) =>
        Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true);

    [Fact]
    public void DecimalFieldsRejectHugeValuesWithoutThrowing()
    {
        Assert.False(Valid(new ProductFormViewModel { TenTui = "Túi", MaLoai = 1, MaThuongHieu = 1, DonGia = Huge, SoLuong = 1 }));
        Assert.False(Valid(new PromotionFormViewModel { TenKM = "KM", PhanTramGiam = 10, DonToiThieu = Huge,
            NgayBatDau = new DateTime(2026, 12, 13), NgayKetThuc = new DateTime(2026, 12, 14) }));
        Assert.False(Valid(new ShippingZoneEditModel { MaKhuVuc = "ZZ", TenKhuVuc = "ZZ", TinhThanh = "ZZ", PhiShip = Huge, ThoiGianGiaoDuKien = "1" }));
        Assert.False(Valid(new ShippingZoneEditModel { MaKhuVuc = "ZZ", TenKhuVuc = "ZZ", TinhThanh = "ZZ", NguongMienPhi = Huge, ThoiGianGiaoDuKien = "1" }));
        Assert.False(Valid(new StoreSettingsEditViewModel { GiftWrapFee = Huge }));
        Assert.False(Valid(new StoreSettingsEditViewModel { FreeShippingThreshold = Huge }));
        Assert.False(Valid(new CustomDesignInput { LoaiTui = "a", MauSac = "b", ChatLieu = "c", NganSach = Huge }));
    }

    [Fact]
    public void DecimalFieldsKeepTheirInclusiveBounds()
    {
        Assert.True(Valid(new ProductFormViewModel { TenTui = "Túi", MaLoai = 1, MaThuongHieu = 1, DonGia = 1000m, SoLuong = 1 }));
        Assert.False(Valid(new ProductFormViewModel { TenTui = "Túi", MaLoai = 1, MaThuongHieu = 1, DonGia = 999.5m, SoLuong = 1 }));
        Assert.True(Valid(new ProductFormViewModel { TenTui = "Túi", MaLoai = 1, MaThuongHieu = 1, DonGia = 1_000_000_000m, SoLuong = 1 }));
        Assert.True(Valid(new StoreSettingsEditViewModel { GiftWrapFee = 10_000_000m }));
        Assert.False(Valid(new StoreSettingsEditViewModel { GiftWrapFee = 10_000_000.5m }));
    }

    [Fact]
    public void InventoryDateFilter_RangeOutside2000To2100ReturnsEmptyNotClampedBoundary()
    {
        var rows = new[]
        {
            new LichSuTonKho { Id = 1, TaoLuc = new DateTime(1999, 12, 31, 18, 0, 0, DateTimeKind.Utc) }, // 2000-01-01 01:00 giờ VN
            new LichSuTonKho { Id = 2, TaoLuc = new DateTime(2026, 12, 13, 1, 0, 0, DateTimeKind.Utc) },
        }.AsQueryable();
        Assert.Empty(InventoryController.ApplyDateRange(rows, null, new DateTime(1990, 5, 5)).ToArray());
        Assert.Empty(InventoryController.ApplyDateRange(rows, new DateTime(1980, 1, 1), new DateTime(1999, 12, 31)).ToArray());
        Assert.Empty(InventoryController.ApplyDateRange(rows, new DateTime(2200, 1, 1), null).ToArray());
        Assert.Equal(new long[] { 1 }, InventoryController.ApplyDateRange(rows, null, new DateTime(2000, 1, 1)).Select(x => x.Id).ToArray());
    }

    [Fact]
    public void InventoryDateFilter_ExtremeDatesDoNotOverflow()
    {
        var rows = new[] { new LichSuTonKho { Id = 1, TaoLuc = new DateTime(2026, 12, 13, 1, 0, 0, DateTimeKind.Utc) } }.AsQueryable();
        Assert.Single(InventoryController.ApplyDateRange(rows, DateTime.MinValue, DateTime.MaxValue).ToArray());
        Assert.Empty(InventoryController.ApplyDateRange(rows, DateTime.MaxValue, null).ToArray());
        Assert.Empty(InventoryController.ApplyDateRange(rows, null, DateTime.MinValue).ToArray());
    }

    [Theory]
    [InlineData("0001-01-01", "2026-12-13")]
    [InlineData("2026-12-01", "9999-12-31")]
    [InlineData("1999-12-31", "2000-01-02")]
    public async Task RevenueCsv_RejectsDatesOutsideSupportedRange(string from, string to)
    {
        var stats = new Mock<IAdminStatsService>(MockBehavior.Strict);
        var controller = new HomeController(stats.Object);
        Assert.IsType<BadRequestObjectResult>(await controller.RevenueCsv(DateTime.Parse(from), DateTime.Parse(to), CancellationToken.None));
        stats.VerifyNoOtherCalls();
    }
}
