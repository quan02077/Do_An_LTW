using System.Text;
using System.Globalization;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Data;
using DoAnLTW.Constants;
using DoAnLTW.Services;
using DoAnLTW.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace DoAnLTW.Areas.Admin.Services
{
    public interface IAdminOrderService
    {
        Task<AdminOrderIndexViewModel> GetAllAsync(string? keyword = null, string? trangThai = null, CancellationToken cancellationToken = default, int page = 1);
        Task<byte[]> ExportCsvAsync(string? keyword, string? trangThai, CancellationToken cancellationToken = default);
        Task<AdminOrderFormViewModel?> GetByIdAsync(int maDh, CancellationToken cancellationToken = default);
        Task<ServiceResult> UpdateStatusAsync(int maDh, string trangThaiMoi, CancellationToken cancellationToken = default);
        Task<ServiceResult> ConfirmPaymentAsync(int maDh, CancellationToken ct = default);
    }

    public class AdminOrderService(DbContext_TuiXach db, INotificationService notificationService,
        TimeProvider? timeProvider = null) : IAdminOrderService
    {
        // 1. lay danh sach tat ca don hang co loc va tim kiem
        public async Task<AdminOrderIndexViewModel> GetAllAsync(string? keyword = null, string? trangThai = null, CancellationToken cancellationToken = default, int page = 1)
        {
            var query = FilterOrders(keyword, trangThai);

            // sap xep don moi nhat len dau (thêm maDH để thứ tự cố định khi trùng ngày đặt)
            var total = await query.CountAsync(cancellationToken);
            page = Math.Clamp(page, 1, Math.Max(1, (total + 14) / 15));
            var donHangs = await query
                .OrderByDescending(d => d.ngayDat)
                .ThenByDescending(d => d.maDH)
                .Skip((page - 1) * 15).Take(15)
                .Select(d => new AdminOrderViewModel
                {
                    MaDH = d.maDH,
                    MaKH = d.maKH,
                    TenKH = d.KhachHang != null ? d.KhachHang.hoTen : "Khách vãng lai",
                    Email = d.KhachHang != null && d.KhachHang.email != null ? d.KhachHang.email : "",
                    SDT = d.KhachHang != null && d.KhachHang.sdt != null ? d.KhachHang.sdt : "",
                    NgayDat = d.ngayDat,
                    TongTien = d.tongTien,
                    TrangThai = d.trangThai,
                    TrangThaiThanhToan = d.trangThaiThanhToan,
                    DiaChiNhan = d.diaChiNhan,
                    LaQuaTang = d.laQuaTang,
                    NgayHenGiao = d.ngayHenGiao,
                    KhungGioGiao = d.khungGioGiao,
                    CanHoanTien = d.canHoanTien,
                    CanXuLyThanhToan = d.canXuLyThanhToan
                })
                .ToListAsync(cancellationToken);

            return new AdminOrderIndexViewModel
            {
                DonHangs = donHangs,
                TotalResults = total,
                Page = page,
                Keyword = keyword,
                SelectedTrangThai = trangThai,
                TrangThaiOptions = OrderStatus.All.Select(s => new SelectListItem
                {
                    Value = s,
                    Text = s,
                    Selected = (s == trangThai)
                }).ToList()
            };
        }

        private IQueryable<DonHang> FilterOrders(string? keyword, string? trangThai)
        {
            keyword = SearchText.Clean(keyword);
            var query = db.DonHangs.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                int? id = int.TryParse(kw.StartsWith("dh") ? kw[2..] : kw, out var number) ? number : null;
                query = query.Where(d =>
                    (id != null && d.maDH == id) ||
                    (d.KhachHang != null && d.KhachHang.hoTen.ToLower().Contains(kw)) ||
                    (d.KhachHang != null && d.KhachHang.sdt != null && d.KhachHang.sdt.Contains(kw)) ||
                    d.tenNguoiNhan.ToLower().Contains(kw));
            }
            if (!string.IsNullOrWhiteSpace(trangThai) && trangThai != "all")
                query = query.Where(d => d.trangThai == trangThai);
            return query;
        }

        public async Task<byte[]> ExportCsvAsync(string? keyword, string? trangThai, CancellationToken cancellationToken = default)
        {
            var rows = await FilterOrders(keyword, trangThai)
                .OrderByDescending(d => d.ngayDat).ThenByDescending(d => d.maDH)
                .Take(10000)
                .Select(d => new { d.maDH, d.ngayDat, Name = d.KhachHang != null ? d.KhachHang.hoTen : "Khách vãng lai",
                    d.trangThai, d.phuongThucThanhToan, d.tongTien })
                .ToListAsync(cancellationToken);
            var csv = new StringBuilder("\uFEFFMã đơn,Ngày đặt,Khách hàng,Trạng thái,Phương thức thanh toán,Tổng tiền\r\n");
            foreach (var row in rows)
                csv.AppendJoin(',', CsvCell.Escape($"DH{row.maDH:D2}"),
                    CsvCell.Escape(row.ngayDat.ToString("dd/MM/yyyy HH:mm")), CsvCell.Escape(row.Name),
                    CsvCell.Escape(row.trangThai), CsvCell.Escape(row.phuongThucThanhToan),
                    CsvCell.Escape(row.tongTien.ToString(CultureInfo.InvariantCulture))).Append("\r\n");
            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        // 2. lay chi tiet mot don hang de xem va cap nhat trang thai
        public async Task<AdminOrderFormViewModel?> GetByIdAsync(int maDh, CancellationToken cancellationToken = default)
        {
            var donHang = await db.DonHangs
                .AsNoTracking()
                .Include(d => d.KhachHang)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.TuiXach)
                        .ThenInclude(t => t!.HinhAnhTuis)
                .FirstOrDefaultAsync(d => d.maDH == maDh, cancellationToken);

            if (donHang == null) return null;

            var items = donHang.ChiTietDonHangs.Select(ct => new AdminOrderItemViewModel
            {
                MaTui = ct.maTui,
                TenTui = ct.TuiXach != null ? ct.TuiXach.tenTui : "Túi xách",
                HinhAnh = ct.TuiXach?.HinhAnhTuis.OrderByDescending(h => h.laAnhChinh).ThenBy(h => h.thuTu).FirstOrDefault()?.tenHinhAnh,
                SoLuong = ct.soLuong,
                DonGia = ct.donGia
            }).ToList();

            return new AdminOrderFormViewModel
            {
                MaDH = donHang.maDH,
                MaKH = donHang.maKH,
                TenKH = donHang.KhachHang != null ? donHang.KhachHang.hoTen : "Khách vãng lai",
                Email = donHang.KhachHang != null && donHang.KhachHang.email != null ? donHang.KhachHang.email : "",
                SDT = donHang.KhachHang != null && donHang.KhachHang.sdt != null ? donHang.KhachHang.sdt : "",
                NgayDat = donHang.ngayDat,
                TongTien = donHang.tongTien,
                TrangThai = donHang.trangThai,
                PhuongThucThanhToan = donHang.phuongThucThanhToan,
                TrangThaiThanhToan = donHang.trangThaiThanhToan,
                NgayThanhToan = donHang.ngayThanhToan,
                DiaChiNhan = donHang.diaChiNhan,
                TenNguoiNhan = donHang.tenNguoiNhan,
                SdtNguoiNhan = donHang.sdtNguoiNhan,
                GhiChu = donHang.ghiChu,
                LaQuaTang = donHang.laQuaTang,
                GoiQua = donHang.goiQua,
                PhiGoiQua = donHang.phiGoiQua,
                AnGiaTrenPhieu = donHang.anGiaTrenPhieu,
                LoiNhanThiep = donHang.loiNhanThiep,
                NgayHenGiao = donHang.ngayHenGiao,
                KhungGioGiao = donHang.khungGioGiao,
                PhiVanChuyen = donHang.phiVanChuyen,
                KhuVucGiao = donHang.khuVucGiao,
                ThoiGianGiaoDuKien = donHang.thoiGianGiaoDuKien,
                CanHoanTien = donHang.canHoanTien,
                CanXuLyThanhToan = donHang.canXuLyThanhToan,
                // chỉ đưa ra các trạng thái được phép chuyển tới từ trạng thái hiện tại
                TrangThaiOptions = OrderStatus.GetNextStatuses(donHang.trangThai)
                    .Select(s => new SelectListItem { Value = s, Text = s })
                    .ToList(),
                ChiTietDonHangs = items
            };
        }

        public async Task<ServiceResult> ConfirmPaymentAsync(int maDh, CancellationToken ct = default)
        {
            try
            {
                return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
                {
                    await ConcurrencyGuard.LockOrderAsync(db, maDh, ct);
                    var order = await db.DonHangs.SingleOrDefaultAsync(d => d.maDH == maDh, ct);
                    if (order is null)
                        return ServiceResult.Fail("Không tìm thấy đơn hàng.");
                    if (order.phuongThucThanhToan != PaymentMethod.ChuyenKhoan)
                        return ServiceResult.Fail("Chỉ đối soát chuyển khoản cho đơn chuyển khoản.");
                    if (order.trangThai == OrderStatus.DaHuy)
                        return ServiceResult.Fail(order.ghiChu?.Contains(OrderMessages.AutoCancelNote) == true
                            ? "Đơn đã tự hủy do quá hạn thanh toán và kho đã được hoàn lại nên không thể xác nhận đã nhận tiền. Nếu khách đã chuyển tiền, hãy hoàn tiền hoặc nhờ khách đặt lại đơn."
                            : "Đơn đã hủy nên không thể xác nhận thanh toán.");
                    if (order.trangThaiThanhToan == PaymentStatus.DaThanhToan)
                        return ServiceResult.Fail("Đơn đã được xác nhận thanh toán.");

                    order.trangThaiThanhToan = PaymentStatus.DaThanhToan;
                    order.ngayThanhToan = VietnamTime.GetNow(timeProvider);
                    OrderTimeline.Add(db, maDh, OrderTimelineEvent.DaThanhToan, "Nhân viên xác nhận đã nhận tiền.", "Nhân viên");
                    await db.SaveChangesAsync(ct);
                    return ServiceResult.Ok();
                }, ConcurrencyMessages.OrderBusy, ct: ct);
            }
            catch (InvalidOperationException ex)
            {
                return ServiceResult.Fail(ex.Message);
            }
        }

        // 3. cap nhat trang thai don hang
        public async Task<ServiceResult> UpdateStatusAsync(int maDh, string trangThaiMoi, CancellationToken cancellationToken = default)
        {
            DonHang? donHang = null;
            string? trangThaiCu = null;
            ServiceResult result;
            try
            {
                // cùng khóa đơn với OrderService của khách hàng: admin và khách (hoặc hai admin) cùng thao tác một đơn
                // sẽ xếp hàng, người đến sau thấy trạng thái mới và nhận thông báo rõ ràng thay vì hoàn kho hai lần.
                result = await ConcurrencyGuard.RunSerializableAsync(db, async () =>
                {
                    donHang = null;
                    await ConcurrencyGuard.LockOrderAsync(db, maDh, cancellationToken);
                    donHang = await db.DonHangs
                        .Include(d => d.ChiTietDonHangs)
                        .FirstOrDefaultAsync(d => d.maDH == maDh, cancellationToken);

                    if (donHang == null) return ServiceResult.Fail("Không tìm thấy đơn hàng.");

                    if (!OrderStatus.CanTransition(donHang.trangThai, trangThaiMoi))
                    {
                        var next = OrderStatus.GetNextStatuses(donHang.trangThai);
                        return ServiceResult.Fail(next.Count == 0
                            ? $"Đơn hàng đã được cập nhật bởi người khác và đang ở trạng thái '{donHang.trangThai}' nên không thể thay đổi nữa. Vui lòng tải lại trang."
                            : $"Không thể chuyển từ '{donHang.trangThai}' sang '{trangThaiMoi}'. Chỉ được chuyển sang: {string.Join(", ", next)}. Nếu đơn vừa được người khác cập nhật, vui lòng tải lại trang.");
                    }

                    if (donHang.phuongThucThanhToan == PaymentMethod.ChuyenKhoan &&
                        donHang.trangThaiThanhToan != PaymentStatus.DaThanhToan &&
                        (trangThaiMoi == OrderStatus.DangGiao || trangThaiMoi == OrderStatus.HoanTat))
                    {
                        return ServiceResult.Fail("Phải xác nhận đã nhận tiền chuyển khoản trước khi giao hoặc hoàn tất đơn.");
                    }

                    // chuyển sang 'Đã hủy' thì hoàn trả số lượng tồn kho
                    if (trangThaiMoi == OrderStatus.DaHuy)
                    {
                        await StockRestorer.RestoreAsync(db, donHang.ChiTietDonHangs, cancellationToken);
                        await CouponUsage.ReleaseAsync(db, donHang.maDH, cancellationToken);
                    }

                    trangThaiCu = donHang.trangThai;
                    if (donHang.phuongThucThanhToan == PaymentMethod.COD && trangThaiMoi == OrderStatus.HoanTat &&
                        donHang.trangThaiThanhToan != PaymentStatus.DaThanhToan)
                    {
                        donHang.trangThaiThanhToan = PaymentStatus.DaThanhToan;
                        donHang.ngayThanhToan = VietnamTime.GetNow(timeProvider);
                    }
                    donHang.trangThai = trangThaiMoi;
                    OrderTimeline.Add(db, maDh, trangThaiMoi switch
                    {
                        OrderStatus.DangGiao => OrderTimelineEvent.DangGiao,
                        OrderStatus.HoanTat => OrderTimelineEvent.HoanTat,
                        OrderStatus.DaHuy => OrderTimelineEvent.DaHuy,
                        _ => trangThaiMoi
                    }, trangThaiMoi == OrderStatus.DaHuy ? "Cửa hàng hủy đơn, kho đã hoàn lại." : null, "Nhân viên");
                    if (donHang.trangThaiThanhToan == PaymentStatus.DaThanhToan && donHang.phuongThucThanhToan == PaymentMethod.COD && trangThaiMoi == OrderStatus.HoanTat)
                        OrderTimeline.Add(db, maDh, OrderTimelineEvent.DaThanhToan, "Thu tiền khi giao hàng (COD).", "Nhân viên");
                    if (trangThaiMoi == OrderStatus.HoanTat && !await db.SerialTuis.AnyAsync(x => x.MaDH == maDh, cancellationToken))
                    {
                        var monthsText = await db.CauHinhCuaHangs.AsNoTracking()
                            .Where(x => x.Khoa == "warranty.months").Select(x => x.GiaTri).FirstOrDefaultAsync(cancellationToken);
                        var months = int.TryParse(monthsText, out var configured) && configured is >= 1 and <= 120 ? configured : 12;
                        var soldAt = VietnamTime.GetNow(timeProvider);
                        foreach (var line in donHang.ChiTietDonHangs)
                        {
                            for (var sequence = 1; sequence <= line.soLuong; sequence++)
                            {
                                db.SerialTuis.Add(new SerialTui
                                {
                                    MaSerial = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)),
                                    MaDH = maDh, MaTui = line.maTui, ThuTu = sequence,
                                    NgayBan = soldAt, HanBaoHanh = soldAt.AddMonths(months)
                                });
                            }
                        }
                    }
                    await db.SaveChangesAsync(cancellationToken);
                    return ServiceResult.Ok();
                }, ConcurrencyMessages.OrderBusy, ct: cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                return ServiceResult.Fail(ex.Message);
            }

            if (!result.Success || donHang is null) return result;

            // gửi thông báo cho khách hàng sau khi đã commit trạng thái mới
            await notificationService.NotifyOrderStatusChangedAsync(new OrderNotification(
                donHang.maDH,
                donHang.MaHienThi,
                donHang.maKH,
                donHang.tenNguoiNhan,
                donHang.tongTien,
                donHang.ngayDat,
                donHang.trangThai,
                trangThaiCu), cancellationToken);

            return ServiceResult.Ok();
        }
    }
}
