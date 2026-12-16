using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class OrderTimelineTests
{
    [Fact]
    public async Task AdminStatusChanges_AppendTimelineRows_InOrder()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "N" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "T", maLoai = 1, maThuongHieu = 1, donGia = 1000, soLuong = 5 });
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "A", sdt = "0900000001" });
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = 1, XacNhanThongTinLuc = DateTime.Now, trangThai = OrderStatus.ChoDuyet, phuongThucThanhToan = PaymentMethod.COD, tongTien = 1000,
            tenNguoiNhan = "A", sdtNguoiNhan = "0900000001", diaChiNhan = "x", ChiTietDonHangs = [new ChiTietDonHang { maTui = 1, soLuong = 1, donGia = 1000, thanhTien = 1000 }] });
        await db.SaveChangesAsync();
        var service = new AdminOrderService(db, new Mock<INotificationService>().Object);
        Assert.True((await service.UpdateStatusAsync(1, OrderStatus.DangGiao)).Success);
        Assert.True((await service.UpdateStatusAsync(1, OrderStatus.HoanTat)).Success);
        var kinds = (await db.DonHangLichSus.AsNoTracking().OrderBy(x => x.Id).ToListAsync()).Select(x => x.Loai).ToList();
        Assert.Equal([OrderTimelineEvent.DangGiao, OrderTimelineEvent.HoanTat, OrderTimelineEvent.DaThanhToan], kinds);
    }

    [SqlServerFact]
    public async Task Checkout_And_Cancel_WriteTimelineAtomically_WithStock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var customer = await env.AddCustomerAsync();
        var product = await env.AddProductAsync(5);
        await env.AddToCartAsync(customer, product, 1);
        var (order, error) = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product], PaymentMethod.ChuyenKhoan));
        Assert.Null(error);
        await using (var db = env.NewContext())
            Assert.True((await env.AdminOrders(db).UpdateStatusAsync(order!.MaDonHang, OrderStatus.DaHuy)).Success);
        await using var verify = env.NewContext();
        var kinds = await verify.DonHangLichSus.Where(x => x.MaDH == order!.MaDonHang).OrderBy(x => x.Id).Select(x => x.Loai).ToListAsync();
        Assert.Equal([OrderTimelineEvent.DatHang, OrderTimelineEvent.ChoThanhToan, OrderTimelineEvent.DaHuy], kinds);
        Assert.Equal(5, await env.StockAsync(product));
    }
}
