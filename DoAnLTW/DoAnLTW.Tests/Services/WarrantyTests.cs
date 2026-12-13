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

    [Fact]
    public async Task CompletingOrder_IssuesOneUniqueSerialPerBag_AndNotTwice()
    {
        using var db = await SeedAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero));
        var service = new AdminOrderService(db, new Mock<INotificationService>().Object, clock);
        Assert.True((await service.UpdateStatusAsync(1, OrderStatus.HoanTat)).Success);
        var serials = await db.SerialTuis.AsNoTracking().ToListAsync();
        Assert.Equal(2, serials.Count);
        Assert.Equal(2, serials.Select(x => x.MaSerial).Distinct().Count());
        Assert.All(serials, x => { Assert.Equal(32, x.MaSerial.Length); Assert.Equal(x.NgayBan.AddMonths(12), x.HanBaoHanh); });
    }

    [Fact]
    public async Task PublicLookup_ReportsStatusWithoutPersonalData_AndRejectsBadFormat()
    {
        using var db = await SeedAsync();
        db.SerialTuis.Add(new SerialTui { MaSerial = new string('A', 32), MaDH = 1, MaTui = 1, ThuTu = 1, NgayBan = VietnamTime.Now.AddMonths(-24), HanBaoHanh = VietnamTime.Now.AddMonths(-12) });
        db.SerialTuis.Add(new SerialTui { MaSerial = new string('B', 32), MaDH = 1, MaTui = 1, ThuTu = 2, NgayBan = VietnamTime.Now, HanBaoHanh = VietnamTime.Now.AddMonths(12) });
        await db.SaveChangesAsync();
        var controller = new WarrantyController(db, new Mock<ICurrentCustomerService>().Object);
        await controller.Index(new string('a', 32), default);
        Assert.Contains("đã hết bảo hành", (string)controller.ViewBag.Message);
        await controller.Index(new string('B', 32), default);
        var ok = (string)controller.ViewBag.Message;
        Assert.Contains("còn bảo hành", ok);
        Assert.DoesNotContain("0900000001", ok);
        await controller.Index("abc", default);
        Assert.Equal("Mã serial không hợp lệ.", (string)controller.ViewBag.Message);
        await controller.Index(new string('C', 32), default);
        Assert.Equal("Không tìm thấy mã bảo hành.", (string)controller.ViewBag.Message);
    }

    [Fact]
    public async Task MyOrder_OtherCustomerGetsNotFound()
    {
        using var db = await SeedAsync(customerId: 1);
        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(2);
        Assert.IsType<NotFoundResult>(await new WarrantyController(db, current.Object).MyOrder(1, default));
        current.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        Assert.IsType<ViewResult>(await new WarrantyController(db, current.Object).MyOrder(1, default));
    }
}
