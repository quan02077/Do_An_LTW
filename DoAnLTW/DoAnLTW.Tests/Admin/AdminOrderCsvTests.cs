using System.Text;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DoAnLTW.Tests.Admin;

public class AdminOrderCsvTests
{
    [Fact]
    public async Task Export_UsesStatusFilterAndSafeCsv()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.AddRange(
            new DonHang { maDH = 1, maKH = 1, KhachHang = new KhachHang { maKH = 1, maTK = 1, hoTen = "=cmd" }, ngayDat = new DateTime(2026, 1, 2), tenNguoiNhan = "=cmd",
                trangThai = OrderStatus.ChoDuyet, phuongThucThanhToan = PaymentMethod.COD, tongTien = 100 },
            new DonHang { maDH = 2, maKH = 1, ngayDat = new DateTime(2026, 1, 3), tenNguoiNhan = "Other",
                trangThai = OrderStatus.HoanTat, phuongThucThanhToan = PaymentMethod.COD, tongTien = 200 });
        await db.SaveChangesAsync();
        var service = new AdminOrderService(db, Mock.Of<INotificationService>());
        var controller = new AdminOrderController(service);

        var file = Assert.IsType<FileContentResult>(await controller.Export(null, OrderStatus.ChoDuyet, default));
        Assert.Equal("text/csv; charset=utf-8", file.ContentType);
        Assert.Equal("don-hang.csv", file.FileDownloadName);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, file.FileContents[..3]);
        var lines = Encoding.UTF8.GetString(file.FileContents).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.Equal("\uFEFFMã đơn,Ngày đặt,Khách hàng,Trạng thái,Phương thức thanh toán,Tổng tiền", lines[0]);
        Assert.Contains("DH01", lines[1]);
        Assert.Contains("\"'=cmd\"", lines[1]);
        Assert.DoesNotContain("DH02", lines[1]);
    }

    [Fact]
    public void Export_InheritsBackOfficeAuthorization()
    {
        var attribute = Assert.Single(typeof(AdminBaseController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(Roles.BackOffice, attribute.Roles);
    }
}
