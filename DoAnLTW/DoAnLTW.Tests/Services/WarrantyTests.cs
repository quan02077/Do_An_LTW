using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Constants;
using DoAnLTW.Controllers;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class WarrantyTests
{
    private static async Task<DoAnLTW.Data.DbContext_TuiXach> SeedAsync(int customerId = 1)
    {
        var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi tote", maLoai = 1, maThuongHieu = 1, donGia = 1000, soLuong = 5 });
        db.KhachHangs.AddRange(new KhachHang { maKH = 1, hoTen = "A", sdt = "0900000001" }, new KhachHang { maKH = 2, hoTen = "B", sdt = "0900000002" });
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = customerId, trangThai = OrderStatus.DangGiao, tongTien = 2000, tenNguoiNhan = "A", sdtNguoiNhan = "0900000001", diaChiNhan = "x",
            phuongThucThanhToan = PaymentMethod.COD, ChiTietDonHangs = [new ChiTietDonHang { maTui = 1, soLuong = 2, donGia = 1000, thanhTien = 2000 }] });
        await db.SaveChangesAsync();
        return db;
    }

    private static WarrantyController Controller(DoAnLTW.Data.DbContext_TuiXach db, int customerId = 1)
    {
        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(customerId);
        return new WarrantyController(db, current.Object, new OrderTrackingService(db),
            Microsoft.Extensions.Options.Options.Create(new DoAnLTW.Infrastructure.StoreSettings()));
    }

    [Fact]
    public async Task MyOrder_OnlyOwnerSeesItems_AndExpiryStartsAtOrderDate()
    {
        using var db = await SeedAsync();
        var order = await db.DonHangs.SingleAsync();
        order.ngayDat = VietnamTime.Now.AddMonths(-1);
        order.trangThai = OrderStatus.HoanTat;
        await db.SaveChangesAsync();
        Assert.IsType<NotFoundResult>(await Controller(db, 2).MyOrder(1, default));
        var result = Assert.IsType<ViewResult>(await Controller(db).MyOrder(1, default));
        var warranty = Assert.IsType<WarrantyController.WarrantyResult>(result.Model);
        Assert.True(warranty.Eligible);
        Assert.Equal(2, warranty.Items.Single().Quantity);
        Assert.Equal(order.ngayDat.AddMonths(12), warranty.Items.Single().Expires);
        Assert.True(warranty.Items.Single().Active);
    }

    [Fact]
    public async Task PublicLookup_UsesOrderAndPhone_WithSameFailureMessage()
    {
        using var db = await SeedAsync();
        (await db.DonHangs.SingleAsync()).trangThai = OrderStatus.HoanTat;
        await db.SaveChangesAsync();
        var controller = Controller(db);
        var ok = Assert.IsType<ViewResult>(await controller.Index(" dh01 ", " 0900000001 ", default));
        var warranty = Assert.IsType<WarrantyController.WarrantyResult>(ok.Model);
        Assert.True(warranty.Eligible);
        Assert.Equal("T\u00fai tote", warranty.Items.Single().Product);
        Assert.DoesNotContain("0900000001", warranty.ToString());
        await controller.Index("DH999", "0900000001", default);
        var wrongOrder = (string)controller.ViewBag.Message;
        await controller.Index("DH1", "0999999999", default);
        Assert.Equal(wrongOrder, (string)controller.ViewBag.Message);
    }

    [Theory]
    [InlineData("?? h?y")]
    [InlineData("Ch? duy?t")]
    public async Task IneligibleOrder_HidesItems(string status)
    {
        using var db = await SeedAsync();
        (await db.DonHangs.SingleAsync()).trangThai = status;
        await db.SaveChangesAsync();
        var result = Assert.IsType<ViewResult>(await Controller(db).MyOrder(1, default));
        Assert.False(Assert.IsType<WarrantyController.WarrantyResult>(result.Model).Eligible);
    }
}
