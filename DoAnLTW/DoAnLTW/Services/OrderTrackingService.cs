using DoAnLTW.Data;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface IOrderTrackingService
{
    Task<OrderTrackingResultViewModel?> TrackOrderAsync(OrderTrackingSearchViewModel request, CancellationToken ct = default);
}

public class OrderTrackingService(DbContext_TuiXach db, TimeProvider? timeProvider = null) : IOrderTrackingService
{
    public async Task<OrderTrackingResultViewModel?> TrackOrderAsync(OrderTrackingSearchViewModel request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.MaDonHang) || string.IsNullOrWhiteSpace(request.SoDienThoai))
        {
            return null;
        }

        var trimmedCode = request.MaDonHang.Trim();
        var trimmedPhone = request.SoDienThoai.Trim();
        if (trimmedCode.Length > 20 || trimmedPhone.Length > 20)
        {
            return null;
        }

        var rawCode = trimmedCode.ToLowerInvariant();
        var numericPart = rawCode.StartsWith("dh") ? rawCode[2..] : rawCode;
        int? maDhTim = int.TryParse(numericPart, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var so) && so > 0 ? so : null;
        if (!maDhTim.HasValue)
        {
            return null;
        }

        var normalizedPhone = PhoneNumber.Normalize(trimmedPhone);
        if (normalizedPhone is null)
        {
            return null;
        }

        var order = await db.DonHangs
            .AsNoTracking()
            .Include(d => d.KhachHang)
            .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ctdh => ctdh.TuiXach)
                    .ThenInclude(tx => tx!.HinhAnhTuis)
            .Include(d => d.LichSu)
            .FirstOrDefaultAsync(d => d.maDH == maDhTim.Value, ct);

        if (order is null)
        {
            return null;
        }

        var recipientPhone = PhoneNumber.Normalize(order.sdtNguoiNhan);
        var customerPhone = PhoneNumber.Normalize(order.KhachHang?.sdt);
        if (!string.Equals(recipientPhone, normalizedPhone, StringComparison.Ordinal) &&
            !string.Equals(customerPhone, normalizedPhone, StringComparison.Ordinal))
        {
            return null;
        }

        // 3. Chuyển đổi dữ liệu sang ViewModel
        var result = new OrderTrackingResultViewModel
        {
            MaDH = order.maDH,
            NgayDat = order.ngayDat,
            TrangThai = order.trangThai,
            TenNguoiNhan = order.tenNguoiNhan,
            SdtNguoiNhan = order.sdtNguoiNhan,
            DiaChiNhan = order.diaChiNhan,
            PhuongThucThanhToan = order.phuongThucThanhToan,
            TrangThaiThanhToan = order.trangThaiThanhToan,
            TongTien = order.tongTien,
            GhiChu = order.ghiChu,
            LaQuaTang = order.laQuaTang,
            GoiQua = order.goiQua,
            PhiGoiQua = order.phiGoiQua,
            AnGiaTrenPhieu = order.anGiaTrenPhieu,
            LoiNhanThiep = order.loiNhanThiep,
            NgayHenGiao = order.ngayHenGiao,
            KhungGioGiao = order.khungGioGiao,
            PhiVanChuyen = order.phiVanChuyen,
            KhuVucGiao = order.khuVucGiao,
            ThoiGianGiaoDuKien = order.thoiGianGiaoDuKien,
            LichSu = order.LichSu.OrderBy(x => x.TaoLuc).ThenBy(x => x.Id).Select(x => new OrderTimelineEntry(x.TaoLuc.AddHours(7), x.Loai, x.GhiChu)).ToList(),
            NowOverride = timeProvider is null ? null : VietnamTime.GetNow(timeProvider),
            ChiTietDonHangs = order.ChiTietDonHangs.Select(item => new OrderTrackingItemViewModel
            {
                MaTui = item.maTui,
                TenTui = item.TuiXach?.tenTui ?? "Sản phẩm",
                SoLuong = item.soLuong,
                DonGia = item.donGia,
                ThanhTien = item.thanhTien,
                HinhAnh = item.TuiXach?.HinhAnhTuis.OrderBy(h => h.thuTu).FirstOrDefault()?.tenHinhAnh
            }).ToList()
        };

        return result;
    }
}
