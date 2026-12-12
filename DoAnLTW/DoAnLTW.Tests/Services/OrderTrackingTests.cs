using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Constants;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class OrderTrackingTests
{
    [Fact]
    public async Task TrackOrderAsync_InvalidInput_ReturnsNull()
    {
        using var db = TestDbContextFactory.Create();
        var service = new OrderTrackingService(db);

        // Mã đơn trống
        var res1 = await service.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = "", SoDienThoai = "0901234567" });
        Assert.Null(res1);

        // Số điện thoại trống
        var res2 = await service.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = "DH01", SoDienThoai = "" });
        Assert.Null(res2);

        // Mã đơn không hợp lệ (không chứa số)
        var res3 = await service.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = "ABC", SoDienThoai = "0901234567" });
        Assert.Null(res3);
    }

    [Fact]
    public async Task TrackOrderAsync_CorrectCodeAndPhone_ReturnsOrderDetails()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách thử", sdt = "0900000000" });

        var product = new TuiXach
        {
            maTui = 1,
            tenTui = "Túi xách da cao cấp",
            donGia = 500000,
            soLuong = 10,
            maLoai = 1,
            maThuongHieu = 1
        };
        db.TuiXachs.Add(product);

        var order = new DonHang
        {
            maDH = 1,
            maKH = 1,
            ngayDat = new DateTime(2026, 6, 15, 10, 0, 0),
            trangThai = OrderStatus.DangGiao,
            trangThaiThanhToan = PaymentStatus.DaThanhToan,
            tenNguoiNhan = "Nguyễn Văn A",
            sdtNguoiNhan = "0901234567",
            diaChiNhan = "140 Lê Trọng Tấn, Tân Phú, TP.HCM",
            phuongThucThanhToan = PaymentMethod.COD,
            tongTien = 500000
        };
        db.DonHangs.Add(order);

        var orderItem = new ChiTietDonHang
        {
            maDH = 1,
            maTui = 1,
            soLuong = 1,
            donGia = 500000,
            thanhTien = 500000
        };
        db.ChiTietDonHangs.Add(orderItem);
        await db.SaveChangesAsync();

        var service = new OrderTrackingService(db);

        // Tra cứu bằng mã "DH01"
        var result1 = await service.TrackOrderAsync(new OrderTrackingSearchViewModel
        {
            MaDonHang = "DH01",
            SoDienThoai = "0901234567"
        });

        Assert.NotNull(result1);
        Assert.Equal(1, result1.MaDH);
        Assert.Equal("DH01", result1.MaHienThi);
        Assert.Equal("Nguyễn Văn A", result1.TenNguoiNhan);
        Assert.Equal(OrderStatus.DangGiao, result1.TrangThai);
        Assert.Equal(PaymentStatus.DaThanhToan, result1.TrangThaiThanhToan);
        Assert.Equal(2, result1.StepIndex);
        Assert.Single(result1.ChiTietDonHangs);
        Assert.Equal("Túi xách da cao cấp", result1.ChiTietDonHangs[0].TenTui);

        // Tra cứu bằng mã dạng số "1"
        var result2 = await service.TrackOrderAsync(new OrderTrackingSearchViewModel
        {
            MaDonHang = "1",
            SoDienThoai = "0901234567"
        });

        Assert.NotNull(result2);
        Assert.Equal(1, result2.MaDH);
    }

    [Fact]
    public async Task TrackOrderAsync_WrongPhone_ReturnsNull()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách thử", sdt = "0900000000" });

        var order = new DonHang
        {
            maDH = 2,
            maKH = 1,
            ngayDat = new DateTime(2026, 6, 15, 10, 0, 0),
            trangThai = OrderStatus.ChoDuyet,
            tenNguoiNhan = "Trần Thị B",
            sdtNguoiNhan = "0912345678",
            diaChiNhan = "Quận 1, TP.HCM",
            phuongThucThanhToan = PaymentMethod.COD,
            tongTien = 350000
        };
        db.DonHangs.Add(order);
        await db.SaveChangesAsync();

        var service = new OrderTrackingService(db);

        // Sai số điện thoại -> không được phép xem đơn (bảo mật)
        var result = await service.TrackOrderAsync(new OrderTrackingSearchViewModel
        {
            MaDonHang = "DH02",
            SoDienThoai = "0999999999"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task TrackOrderAsync_CompletedOrder_ActivatesWarranty()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách thử", sdt = "0900000000" });

        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 3, 0, 0, TimeSpan.Zero));
        var order = new DonHang
        {
            maDH = 3,
            maKH = 1,
            ngayDat = new DateTime(2026, 6, 5, 10, 0, 0),
            trangThai = OrderStatus.HoanTat,
            tenNguoiNhan = "Lê Văn C",
            sdtNguoiNhan = "0987654321",
            diaChiNhan = "Hà Nội",
            phuongThucThanhToan = PaymentMethod.ChuyenKhoan,
            tongTien = 1200000
        };
        db.DonHangs.Add(order);
        await db.SaveChangesAsync();

        var service = new OrderTrackingService(db, clock);

        var result = await service.TrackOrderAsync(new OrderTrackingSearchViewModel
        {
            MaDonHang = "DH03",
            SoDienThoai = "0987654321"
        });

        Assert.NotNull(result);
        Assert.True(result.IsCompleted);
        Assert.True(result.CoBaoHanh);
        Assert.True(result.ConHanBaoHanh);
        Assert.True(result.SoNgayConLai > 300);
        Assert.Equal(3, result.StepIndex);
    }
}
