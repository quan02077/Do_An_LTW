using DoAnLTW.Data;
using DoAnLTW.Infrastructure;
using Microsoft.Extensions.Options;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public static class OrderStatus
{
    public const string ChoDuyet = "Chờ duyệt";
    public const string DangGiao = "Đang giao";
    public const string HoanTat = "Hoàn tất";
    public const string DaHuy = "Đã hủy";

    public static readonly IReadOnlyList<string> All = [ChoDuyet, DangGiao, HoanTat, DaHuy];

    // luồng trạng thái hợp lệ: Hoàn tất và Đã hủy là trạng thái kết thúc, không đổi được nữa.
    private static readonly Dictionary<string, string[]> Transitions = new()
    {
        [ChoDuyet] = [DangGiao, DaHuy],
        [DangGiao] = [HoanTat, DaHuy],
        [HoanTat] = [],
        [DaHuy] = []
    };

    public static IReadOnlyList<string> GetNextStatuses(string current) =>
        Transitions.TryGetValue(current, out var next) ? next : [];

    public static bool CanTransition(string from, string to) => GetNextStatuses(from).Contains(to);
}

// lưu mã không dấu trong CSDL, hiển thị nhãn tiếng Việt trên giao diện
public static class PaymentMethod
{
    public const string COD = "COD";
    public const string ChuyenKhoan = "ChuyenKhoan";

    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [COD] = "Thanh toán khi nhận hàng (COD)",
        [ChuyenKhoan] = "Chuyển khoản ngân hàng"
    };

    public static bool IsValid(string? code) => code is not null && Labels.ContainsKey(code);
    public static string GetLabel(string? code) => code is not null && Labels.TryGetValue(code, out var label) ? label : "Không rõ";
}

public interface IOrderService
{
    Task<OrderViewModel> CheckoutAsync(int maKh, CheckoutViewModel request, CancellationToken cancellationToken = default);
    Task<CheckoutViewModel> GetCheckoutDefaultsAsync(int maKh, IEnumerable<int> selectedMaTui, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<OrderViewModel>> GetHistoryAsync(int maKh, CancellationToken cancellationToken = default);
    Task<OrderViewModel?> GetByIdAsync(int maKh, int maDh, CancellationToken cancellationToken = default);
    Task<ServiceResult> ConfirmReceiverInfoAsync(int maKh, int maDh, string? tenNguoiNhan, string? sdtNguoiNhan, string? diaChiNhan, CancellationToken ct = default);
    Task CancelAsync(int maKh, int maDh, CancellationToken cancellationToken = default);
    Task<PaymentViewModel?> GetPaymentAsync(int maKh, int maDh, CancellationToken ct = default);
    Task<OrderPaymentStatusDto?> GetPaymentStatusAsync(int maKh, int maDh, CancellationToken ct = default);
    Task ConfirmTransferredAsync(int maKh, int maDh, CancellationToken ct = default);
    Task<bool> IsVipAsync(int maKh, CancellationToken ct = default);
    /// <summary>Hủy và hoàn kho các đơn chuyển khoản chưa thanh toán đã quá hạn giữ hàng; trả về số đơn đã hủy.</summary>
    Task<int> ExpireUnpaidTransferOrdersAsync(DateTime now, CancellationToken ct = default);
}

public class OrderService(DbContext_TuiXach db, IProductPricingService pricingService, INotificationService notificationService, IOrderEmailQueue emailQueue, ILogger<OrderService> logger, TimeProvider? timeProvider = null, IConfiguration? configuration = null, IOptions<StoreSettings>? storeSettings = null) : IOrderService
{
    private int HoldMinutes => PendingPayment.GetHoldMinutes(configuration);

    public async Task<OrderViewModel> CheckoutAsync(int maKh, CheckoutViewModel request, CancellationToken ct = default)
    {
        var (order, created) = await ConcurrencyGuard.RunSerializableAsync(db, () => CheckoutCoreAsync(maKh, request, ct),
            ConcurrencyMessages.CheckoutBusy, ct: ct);

        // gửi lại cùng khóa đặt hàng (bấm đúp, F5): trả đơn đã tạo, không thông báo/email lần hai.
        if (!created) return Map(order);

        // gửi thông báo sau khi đã commit giao dịch đặt hàng
        await notificationService.NotifyOrderCreatedAsync(ToNotification(order), ct);

        try
        {
            var khachHang = await db.KhachHangs.AsNoTracking().SingleOrDefaultAsync(x => x.maKH == maKh, ct);
            if (khachHang != null && !string.IsNullOrWhiteSpace(khachHang.email))
            {
                emailQueue.TryEnqueue(khachHang.email, khachHang.hoTen, Map(order));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Không thể đưa email xác nhận đơn {MaDH} vào hàng đợi.", order.maDH);
        }

        return Map(order);
    }

    private async Task<(DonHang Order, bool Created)> CheckoutCoreAsync(int maKh, CheckoutViewModel request, CancellationToken ct)
    {
        DonHang order;
        {
            await ConcurrencyGuard.LockCustomerAsync(db, maKh, ct);
            var selectedIds = request.SelectedMaTui.Distinct().ToList();
            var cartProductIds = selectedIds.Count == 0
                ? []
                : await db.GioHangs.Where(x => x.maKH == maKh)
                    .SelectMany(x => x.ChiTietGioHangs)
                    .Where(x => selectedIds.Contains(x.maTui))
                    .Select(x => x.maTui)
                    .ToListAsync(ct);
            // Mọi luồng sửa khuyến mãi lấy khóa khuyến mãi trước khóa sản phẩm.
            var promotionIds = await db.TuiXachs.AsNoTracking().Where(x => cartProductIds.Contains(x.maTui) && x.maKM != null)
                .Select(x => x.maKM!.Value).Distinct().OrderBy(x => x).ToListAsync(ct);
            var requestedCode = request.MaGiamGia?.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(requestedCode))
            {
                var codePromotionId = await db.KhuyenMais.AsNoTracking().Where(x => x.maGiamGia == requestedCode)
                    .Select(x => (int?)x.maKM).SingleOrDefaultAsync(ct);
                if (codePromotionId.HasValue) promotionIds.Add(codePromotionId.Value);
            }
            foreach (var promotionId in promotionIds.Distinct().OrderBy(x => x))
                await ConcurrencyGuard.LockPromotionAsync(db, promotionId, ct);
            await ConcurrencyGuard.LockProductsAsync(db, cartProductIds, ct);

            var checkoutKey = request.KhoaDatHang is { } rawKey && rawKey != Guid.Empty ? rawKey : (Guid?)null;
            if (checkoutKey is { } key)
            {
                var existing = await db.DonHangs.Include(d => d.ChiTietDonHangs).ThenInclude(d => d.TuiXach).ThenInclude(t => t!.HinhAnhTuis)
                    .SingleOrDefaultAsync(d => d.khoaDatHang == key, ct);
                if (existing is not null)
                {
                    if (existing.maKH != maKh)
                        throw new InvalidOperationException("Phiên đặt hàng không hợp lệ, vui lòng tải lại trang thanh toán.");
                    return (existing, false);
                }
            }

            var cart = await db.GioHangs
                .Include(x => x.ChiTietGioHangs)
                    .ThenInclude(x => x.TuiXach)
                        .ThenInclude(x => x!.KhuyenMai)
                .Include(x => x.ChiTietGioHangs)
                    .ThenInclude(x => x.TuiXach)
                        .ThenInclude(x => x!.HinhAnhTuis)
                .SingleOrDefaultAsync(x => x.maKH == maKh, ct);

            if (cart is null || cart.ChiTietGioHangs.Count == 0)
            {
                throw new InvalidOperationException("Giỏ hàng đang trống.");
            }

            var selectedItems = cart.ChiTietGioHangs.Where(x => selectedIds.Contains(x.maTui)).ToList();
            if (selectedItems.Count == 0)
            {
                throw new InvalidOperationException("Vui lòng chọn ít nhất một sản phẩm để thanh toán.");
            }
            if (selectedItems.Count != selectedIds.Count)
            {
                throw new InvalidOperationException("Giỏ hàng đã thay đổi, vui lòng kiểm tra lại các sản phẩm đã chọn.");
            }

            if (!PaymentMethod.IsValid(request.PhuongThucThanhToan))
            {
                throw new InvalidOperationException("Phương thức thanh toán không hợp lệ.");
            }

            var shortages = selectedItems
                .Where(item => item.TuiXach is null || item.soLuong > item.TuiXach.soLuong)
                .Select(item => item.TuiXach is null
                    ? "một sản phẩm đã ngừng bán"
                    : item.TuiXach.soLuong <= 0
                        ? $"«{item.TuiXach.tenTui}» đã hết hàng"
                        : $"«{item.TuiXach.tenTui}» chỉ còn {item.TuiXach.soLuong}")
                .ToList();
            if (shortages.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Sản phẩm vừa được người khác mua hoặc không đủ số lượng: {string.Join("; ", shortages)}. Vui lòng kiểm tra lại giỏ hàng.");
            }

            var orderTime = (timeProvider ?? TimeProvider.System).GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
            DeliverySchedule.Validate(request.NgayHenGiao, request.KhungGioGiao, orderTime);

            var recipientName = request.TenNguoiNhan.Trim();
            var recipientPhone = request.SdtNguoiNhan.Trim();
            var recipientAddress = request.DiaChiNhan.Trim();
            bool laQuaTang = request.LaQuaTang;
            bool goiQua = false;
            decimal phiGoiQua = 0m;
            bool anGia = false;
            string? loiNhan = null;

            if (laQuaTang)
            {
                if (!string.IsNullOrWhiteSpace(request.TenNguoiNhanQua))
                    recipientName = request.TenNguoiNhanQua.Trim();
                if (!string.IsNullOrWhiteSpace(request.SdtNguoiNhanQua))
                {
                    var giftPhone = request.SdtNguoiNhanQua.Trim();
                    if (!System.Text.RegularExpressions.Regex.IsMatch(giftPhone, @"^0\d{9}$"))
                        throw new InvalidOperationException("Số điện thoại người nhận quà phải gồm 10 chữ số và bắt đầu bằng số 0.");
                    recipientPhone = giftPhone;
                }
                if (!string.IsNullOrWhiteSpace(request.DiaChiNhanQua))
                    recipientAddress = request.DiaChiNhanQua.Trim();

                if (!string.IsNullOrWhiteSpace(request.LoiNhanThiep))
                {
                    loiNhan = request.LoiNhanThiep.Trim();
                    if (loiNhan.Length > DeliverySchedule.MaxGiftMessageLength)
                        throw new InvalidOperationException($"Lời nhắn thiệp không được vượt quá {DeliverySchedule.MaxGiftMessageLength} ký tự.");
                }

                anGia = request.AnGiaTrenPhieu;
                if (request.GoiQua)
                {
                    goiQua = true;
                    phiGoiQua = storeSettings?.Value.GiftWrapFee ?? new StoreSettings().GiftWrapFee;
                }
            }

            var code = request.MaGiamGia?.Trim().ToUpperInvariant();
            var isVip = await IsVipAsync(maKh, ct);
            KhuyenMai? campaignUsed = null;
            var (codePercent, campaign) = await GetDiscountCodePercentAsync(code, maKh, isVip, selectedItems, orderTime, ct);
            campaignUsed = campaign;

            order = new DonHang
            {
                maKH = maKh,
                ngayDat = orderTime,
                maGiamGia = code,
                trangThai = OrderStatus.ChoDuyet,
                diaChiNhan = recipientAddress,
                tenNguoiNhan = recipientName,
                sdtNguoiNhan = recipientPhone,
                phuongThucThanhToan = request.PhuongThucThanhToan,
                trangThaiThanhToan = PaymentStatus.ChuaThanhToan,
                ghiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim(),
                laQuaTang = laQuaTang,
                goiQua = goiQua,
                phiGoiQua = phiGoiQua,
                anGiaTrenPhieu = anGia,
                loiNhanThiep = loiNhan,
                ngayHenGiao = request.NgayHenGiao?.Date,
                khungGioGiao = request.NgayHenGiao.HasValue ? request.KhungGioGiao?.Trim() : null
            };

            foreach (var cartItem in selectedItems)
            {
                var product = cartItem.TuiXach!;
                var price = pricingService.GetPrice(product, order.ngayDat);
                order.ChiTietDonHangs.Add(new ChiTietDonHang
                {
                    maTui = product.maTui,
                    soLuong = cartItem.soLuong,
                    donGia = price.DonGiaApDung,
                    thanhTien = price.DonGiaApDung * cartItem.soLuong
                });
                product.soLuong -= cartItem.soLuong;
            }

            var subTotal = order.ChiTietDonHangs.Sum(x => x.thanhTien);
            // giá khách thấy lúc mở trang thanh toán khác giá thật bây giờ (Admin đổi giá, khuyến mãi hết/bắt đầu,
            // VIP bị gỡ/cấp): không đặt, để khách xác nhận lại số mới thay vì âm thầm tính khác.
            if ((request.TongTamTinhDaXem is { } seenTotal && seenTotal != subTotal) ||
                (request.DaXemUuDaiVip is { } seenVip && seenVip != isVip))
            {
                throw new PriceChangedException(
                    $"Giá đã thay đổi kể từ lúc bạn mở trang thanh toán (tạm tính mới: {subTotal:N0} đ{(isVip ? ", có ưu đãi VIP" : "")}). Vui lòng kiểm tra lại và xác nhận đặt hàng.");
            }
            order.khoaDatHang = checkoutKey;
            if (!string.IsNullOrEmpty(code))
            {
                order.soTienGiamGia = Math.Round(subTotal * codePercent / 100m, 0, MidpointRounding.AwayFromZero);
                order.tongTien = subTotal - order.soTienGiamGia;
            }
            else if (isVip)
            {
                // Ưu đãi thành viên VIP: giảm giá 5%
                order.tongTien = Math.Round(subTotal * 0.95m, 0, MidpointRounding.AwayFromZero);
                order.soTienGiamGia = subTotal - order.tongTien;
            }
            else
            {
                order.tongTien = subTotal;
            }
            var afterDiscount = order.tongTien;
            order.phiVanChuyen = 0m;
            order.khuVucGiao = null;
            order.thoiGianGiaoDuKien = null;
            order.tongTien = afterDiscount + order.phiGoiQua + order.phiVanChuyen;

            if (order.phuongThucThanhToan == PaymentMethod.ChuyenKhoan &&
                !PaymentViewModel.SoTienHopLe(order.tongTien))
            {
                throw new InvalidOperationException(
                    "Số tiền của đơn không phù hợp để chuyển khoản qua QR. Vui lòng chọn COD.");
            }

            order.LichSu.Add(new DonHangLichSu { Loai = OrderTimelineEvent.DatHang, NguonThucHien = "Khách hàng" });
            if (order.phuongThucThanhToan == PaymentMethod.ChuyenKhoan)
                order.LichSu.Add(new DonHangLichSu { Loai = OrderTimelineEvent.ChoThanhToan, GhiChu = "Chờ khách chuyển khoản theo mã QR." });
            db.DonHangs.Add(order);
            db.ChiTietGioHangs.RemoveRange(selectedItems);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex) && checkoutKey is not null)
            {
                db.ChangeTracker.Clear();
                throw new InvalidOperationException("Phiên đặt hàng không hợp lệ, vui lòng tải lại trang thanh toán.", ex);
            }
            if (campaignUsed is not null)
            {
                // khóa basau:promotion:{maKM} đã giữ từ lúc kiểm giới hạn: ghi lượt dùng trong cùng giao tác đặt hàng
                db.KhuyenMaiSuDungs.Add(new KhuyenMaiSuDung { MaKH = maKh, MaKM = campaignUsed.maKM, MaGiamGia = campaignUsed.maGiamGia!, MaDH = order.maDH });
                await db.SaveChangesAsync(ct);
            }
        }

        return (order, true);
    }

    private async Task<(decimal Percent, KhuyenMai? Campaign)> GetDiscountCodePercentAsync(
        string? code, int maKh, bool isVip, IReadOnlyCollection<ChiTietGioHang> selectedItems,
        DateTime orderTime, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(code))
            return (0m, null);

        if (isVip || selectedItems.Any(x => pricingService.GetPrice(x.TuiXach!, orderTime).SoTienGiam > 0))
            throw new InvalidOperationException("Mã giảm giá không cộng dồn với ưu đãi VIP hoặc khuyến mãi sản phẩm.");

        if (code == BirthdayOffer.Code)
        {
            var birthday = await db.KhachHangs.AsNoTracking()
                .Where(x => x.maKH == maKh)
                .Select(x => x.ngaySinh)
                .SingleOrDefaultAsync(ct);
            if (!BirthdayOffer.IsBirthdayMonth(birthday, orderTime))
                throw new InvalidOperationException("Mã SINHNHAT chỉ dùng trong tháng sinh nhật đã lưu trong hồ sơ.");

            var usedBirthday = await db.DonHangs.AnyAsync(x => x.maKH == maKh && x.maGiamGia == code
                && x.ngayDat.Year == orderTime.Year && x.trangThai != OrderStatus.DaHuy, ct);
            if (usedBirthday)
                throw new InvalidOperationException("Mã SINHNHAT đã được dùng trong năm nay.");

            return (BirthdayOffer.Percent, null);
        }

        var campaign = await db.KhuyenMais.AsNoTracking().SingleOrDefaultAsync(x => x.maGiamGia == code, ct);
        if (campaign == null || !campaign.trangThai
            || orderTime.Date < campaign.ngayBatDau.Date || orderTime.Date > campaign.ngayKetThuc.Date
            || await db.TuiXachs.AnyAsync(x => x.maKM == campaign.maKM, ct))
            throw new InvalidOperationException("Mã giảm giá không hợp lệ hoặc chưa đến thời gian sử dụng.");

        // khóa theo khuyến mãi để hai đơn cùng lấy lượt cuối không cùng đếm thiếu (phantom); giữ đến hết giao tác đặt hàng
        await ConcurrencyGuard.LockPromotionAsync(db, campaign.maKM, ct);
        campaign = await db.KhuyenMais.AsNoTracking().SingleOrDefaultAsync(x => x.maKM == campaign.maKM, ct);
        if (campaign is null || campaign.maGiamGia != code || !campaign.trangThai
            || orderTime.Date < campaign.ngayBatDau.Date || orderTime.Date > campaign.ngayKetThuc.Date
            || await db.TuiXachs.AnyAsync(x => x.maKM == campaign.maKM, ct))
            throw new InvalidOperationException("Mã giảm giá không hợp lệ hoặc chưa đến thời gian sử dụng.");
        var subtotal = selectedItems.Sum(x => pricingService.GetPrice(x.TuiXach!, orderTime).DonGiaApDung * x.soLuong);
        if (campaign.DonToiThieu is { } minimum && subtotal < minimum)
            throw new InvalidOperationException($"Mã này áp dụng cho đơn từ {minimum:N0} đ (tạm tính hiện tại {subtotal:N0} đ).");
        var usedByCustomer = await db.KhuyenMaiSuDungs.CountAsync(x => x.MaKM == campaign.maKM && x.MaKH == maKh, ct);
        if (usedByCustomer >= Math.Max(1, campaign.GioiHanMoiNguoi))
            throw new InvalidOperationException(campaign.GioiHanMoiNguoi <= 1
                ? "Mã giảm giá này đã được sử dụng."
                : $"Bạn đã dùng hết {campaign.GioiHanMoiNguoi} lượt của mã này.");
        if (campaign.TongLuotToiDa is { } total && await db.KhuyenMaiSuDungs.CountAsync(x => x.MaKM == campaign.maKM, ct) >= total)
            throw new InvalidOperationException("Mã giảm giá đã hết lượt sử dụng.");

        return (campaign.phanTramGiam, campaign);
    }

    public async Task<CheckoutViewModel> GetCheckoutDefaultsAsync(int maKh, IEnumerable<int> selectedMaTui, CancellationToken ct = default)
    {
        var customer = await db.KhachHangs.AsNoTracking().SingleOrDefaultAsync(x => x.maKH == maKh, ct);
        return new CheckoutViewModel
        {
            SelectedMaTui = selectedMaTui.Distinct().ToList(),
            TenNguoiNhan = customer?.hoTen ?? string.Empty,
            SdtNguoiNhan = customer?.sdt ?? string.Empty,
            DiaChiNhan = customer?.diaChi ?? string.Empty,
            PhuongThucThanhToan = PaymentMethod.COD
        };
    }

    public async Task<IReadOnlyCollection<OrderViewModel>> GetHistoryAsync(int maKh, CancellationToken ct = default)
    {
        var orders = await db.DonHangs
            .Where(x => x.maKH == maKh)
            .Include(x => x.ChiTietDonHangs).ThenInclude(x => x.TuiXach).ThenInclude(x => x!.HinhAnhTuis)
            .Include(x => x.LichSu)
            .OrderByDescending(x => x.ngayDat)
            .ToListAsync(ct);

        return orders.Select(Map).ToList();
    }

    public async Task<OrderViewModel?> GetByIdAsync(int maKh, int maDh, CancellationToken ct = default)
    {
        var order = await db.DonHangs.AsNoTracking()
            .Where(x => x.maKH == maKh && x.maDH == maDh)
            .Include(x => x.ChiTietDonHangs).ThenInclude(x => x.TuiXach).ThenInclude(x => x!.HinhAnhTuis)
            .Include(x => x.LichSu)
            .SingleOrDefaultAsync(ct);
        return order is null ? null : Map(order);
    }

    public async Task<ServiceResult> ConfirmReceiverInfoAsync(int maKh, int maDh, string? tenNguoiNhan, string? sdtNguoiNhan, string? diaChiNhan, CancellationToken ct = default)
    {
        try
        {
            return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                await ConcurrencyGuard.LockOrderAsync(db, maDh, ct);
                var order = await db.DonHangs.SingleOrDefaultAsync(d => d.maDH == maDh && d.maKH == maKh, ct);
                if (order is null) return ServiceResult.Fail("Không tìm thấy đơn hàng.");
                if (order.XacNhanThongTinLuc != null) return ServiceResult.Fail("Địa chỉ giao hàng của đơn này đã được xác nhận.");
                if (order.trangThai != OrderStatus.ChoDuyet) return ServiceResult.Fail("Đơn không còn ở trạng thái Chờ duyệt.");

                var fields = new CheckoutViewModel
                {
                    TenNguoiNhan = tenNguoiNhan?.Trim() ?? string.Empty,
                    SdtNguoiNhan = sdtNguoiNhan?.Trim() ?? string.Empty,
                    DiaChiNhan = diaChiNhan?.Trim() ?? string.Empty
                };
                var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
                System.ComponentModel.DataAnnotations.Validator.TryValidateProperty(fields.TenNguoiNhan, new System.ComponentModel.DataAnnotations.ValidationContext(fields) { MemberName = nameof(fields.TenNguoiNhan) }, errors);
                System.ComponentModel.DataAnnotations.Validator.TryValidateProperty(fields.SdtNguoiNhan, new System.ComponentModel.DataAnnotations.ValidationContext(fields) { MemberName = nameof(fields.SdtNguoiNhan) }, errors);
                System.ComponentModel.DataAnnotations.Validator.TryValidateProperty(fields.DiaChiNhan, new System.ComponentModel.DataAnnotations.ValidationContext(fields) { MemberName = nameof(fields.DiaChiNhan) }, errors);
                if (errors.Count > 0) return ServiceResult.Fail(errors[0].ErrorMessage ?? "Thông tin người nhận không hợp lệ.");

                order.tenNguoiNhan = fields.TenNguoiNhan;
                order.sdtNguoiNhan = fields.SdtNguoiNhan;
                order.diaChiNhan = fields.DiaChiNhan;
                order.XacNhanThongTinLuc = VietnamTime.GetNow(timeProvider);
                OrderTimeline.Add(db, maDh, OrderTimelineEvent.XacNhanThongTin, null, "Khách hàng");
                await db.SaveChangesAsync(ct);
                return ServiceResult.Ok();
            }, ConcurrencyMessages.OrderBusy, ct: ct);
        }
        catch (InvalidOperationException ex) { return ServiceResult.Fail(ex.Message); }
    }

    private IQueryable<DonHang> DonChoChuyenKhoan(int maKh, int maDh) =>
        db.DonHangs.Where(d => d.maDH == maDh && d.maKH == maKh &&
            d.phuongThucThanhToan == PaymentMethod.ChuyenKhoan &&
            d.trangThai == OrderStatus.ChoDuyet &&
            d.trangThaiThanhToan == PaymentStatus.ChuaThanhToan);

    public async Task<PaymentViewModel?> GetPaymentAsync(int maKh, int maDh, CancellationToken ct = default)
    {
        var row = await DonChoChuyenKhoan(maKh, maDh).AsNoTracking()
            .Select(d => new { d.maDH, d.tongTien, d.ngayDat, d.phiVanChuyen })
            .SingleOrDefaultAsync(ct);
        if (row is null) return null;
        var hold = HoldMinutes;
        return new PaymentViewModel(row.maDH, row.tongTien, hold > 0 ? row.ngayDat.AddMinutes(hold) : null, row.phiVanChuyen);
    }

    public async Task<OrderPaymentStatusDto?> GetPaymentStatusAsync(int maKh, int maDh, CancellationToken ct = default)
    {
        var row = await db.DonHangs.AsNoTracking()
            .Where(d => d.maDH == maDh && d.maKH == maKh)
            .Select(d => new { d.maDH, d.trangThai, d.trangThaiThanhToan, d.ngayThanhToan })
            .SingleOrDefaultAsync(ct);
        if (row is null) return null;
        return new OrderPaymentStatusDto(
            row.maDH,
            $"DH{row.maDH:D2}",
            row.trangThai,
            row.trangThaiThanhToan,
            PaymentStatus.GetLabel(row.trangThaiThanhToan),
            row.ngayThanhToan,
            row.trangThaiThanhToan == PaymentStatus.DaThanhToan);
    }

    public async Task<int> ExpireUnpaidTransferOrdersAsync(DateTime now, CancellationToken ct = default)
    {
        var hold = HoldMinutes;
        if (hold <= 0) return 0;
        var cutoff = now.AddMinutes(-hold);
        var confirmationCutoff = now.AddHours(-PendingPayment.ConfirmationHoldHours);

        var candidateIds = await db.DonHangs.AsNoTracking()
            .Where(d => d.phuongThucThanhToan == PaymentMethod.ChuyenKhoan && d.trangThai == OrderStatus.ChoDuyet &&
                        ((d.trangThaiThanhToan == PaymentStatus.ChuaThanhToan && d.ngayDat < cutoff) ||
                         (d.trangThaiThanhToan == PaymentStatus.ChoXacNhan && d.ngayDat < confirmationCutoff)))
            .OrderBy(d => d.ngayDat).Select(d => d.maDH).Take(200).ToListAsync(ct);

        var expired = 0;
        foreach (var maDh in candidateIds)
        {
            db.ChangeTracker.Clear();
            try
            {
                // mỗi đơn một giao dịch riêng: khóa đơn rồi KIỂM LẠI trạng thái; ai nhận được đơn trước (khách hủy,
                // báo chuyển khoản, admin, vòng quét khác) thì bên còn lại thấy trạng thái mới và bỏ qua.
                var order = await ConcurrencyGuard.RunSerializableAsync<DonHang?>(db, async () =>
                {
                    await ConcurrencyGuard.LockOrderAsync(db, maDh, ct);
                    var current = await db.DonHangs.Include(d => d.ChiTietDonHangs)
                        .SingleOrDefaultAsync(d => d.maDH == maDh, ct);
                    if (current is null || current.phuongThucThanhToan != PaymentMethod.ChuyenKhoan ||
                        current.trangThai != OrderStatus.ChoDuyet ||
                        !((current.trangThaiThanhToan == PaymentStatus.ChuaThanhToan && current.ngayDat < cutoff) ||
                          (current.trangThaiThanhToan == PaymentStatus.ChoXacNhan && current.ngayDat < confirmationCutoff)))
                        return null;

                    current.trangThai = OrderStatus.DaHuy;
                    current.ghiChu = AppendSystemNote(current.ghiChu, OrderMessages.AutoCancelNote);
                    await StockRestorer.RestoreAsync(db, current.ChiTietDonHangs, ct);
                    await CouponUsage.ReleaseAsync(db, current.maDH, ct);
                    OrderTimeline.Add(db, current.maDH, OrderTimelineEvent.HetHan, "Quá hạn thanh toán, kho đã được hoàn lại.");
                    await db.SaveChangesAsync(ct);
                    return current;
                }, ConcurrencyMessages.OrderBusy, ct: ct);

                if (order is null) continue;
                expired++;
                await notificationService.NotifyOrderStatusChangedAsync(
                    ToNotification(order) with { TrangThaiCu = OrderStatus.ChoDuyet }, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                db.ChangeTracker.Clear();
                logger.LogWarning(ex, "Không thể tự hủy đơn quá hạn {MaDH}; sẽ thử lại ở vòng sau.", maDh);
            }
        }
        return expired;
    }

    // nối ghi chú hệ thống vào sau ghi chú của khách (giữ nguyên ghi chú khách, tối đa 500 ký tự của cột).
    private static string AppendSystemNote(string? existing, string note)
    {
        var system = $"[Hệ thống] {note}.";
        if (string.IsNullOrWhiteSpace(existing)) return system;
        var room = 500 - system.Length - 3;
        var customerPart = existing.Length > room ? existing[..Math.Max(0, room)] : existing;
        return $"{customerPart} | {system}";
    }

    public async Task ConfirmTransferredAsync(int maKh, int maDh, CancellationToken ct = default)
    {
        var order = await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockOrderAsync(db, maDh, ct);
            var current = await db.DonHangs.SingleOrDefaultAsync(d => d.maDH == maDh && d.maKH == maKh, ct);
            if (current is null)
                throw new InvalidOperationException("Đơn hàng không còn đủ điều kiện báo chuyển khoản.");
            if (current.trangThai == OrderStatus.DaHuy)
                throw new InvalidOperationException(current.ghiChu?.Contains(OrderMessages.AutoCancelNote) == true
                    ? OrderMessages.ExpiredTransferConfirm
                    : "Đơn hàng đã được hủy nên không thể báo chuyển khoản. Nếu bạn đã chuyển tiền, hãy liên hệ shop.");
            if (current.phuongThucThanhToan != PaymentMethod.ChuyenKhoan ||
                current.trangThai != OrderStatus.ChoDuyet ||
                current.trangThaiThanhToan != PaymentStatus.ChuaThanhToan ||
                !PaymentViewModel.SoTienHopLe(current.tongTien))
                throw new InvalidOperationException("Đơn hàng không còn đủ điều kiện báo chuyển khoản.");
            if (HoldMinutes > 0 && VietnamTime.GetNow(timeProvider ?? TimeProvider.System) > current.ngayDat.AddMinutes(HoldMinutes))
                throw new InvalidOperationException(OrderMessages.ExpiredTransferConfirm);

            current.trangThaiThanhToan = PaymentStatus.ChoXacNhan;
            OrderTimeline.Add(db, current.maDH, OrderTimelineEvent.BaoChuyenKhoan, null, "Khách hàng");
            await db.SaveChangesAsync(ct);
            return current;
        }, ConcurrencyMessages.OrderBusy, ct: ct);

        await notificationService.NotifyTransferReportedAsync(ToNotification(order), ct);
    }

    public async Task CancelAsync(int maKh, int maDh, CancellationToken ct = default)
    {
        var order = await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockOrderAsync(db, maDh, ct);
            var current = await db.DonHangs
                .Include(x => x.ChiTietDonHangs)
                .SingleOrDefaultAsync(x => x.maDH == maDh && x.maKH == maKh, ct)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng.");

            if (current.trangThai == OrderStatus.DaHuy)
                throw new InvalidOperationException("Đơn hàng đã được hủy trước đó.");
            if (current.trangThai != OrderStatus.ChoDuyet)
                throw new InvalidOperationException("Chỉ có thể hủy đơn đang chờ duyệt.");
            if (current.trangThaiThanhToan != PaymentStatus.ChuaThanhToan)
                throw new InvalidOperationException("Đơn đã báo chuyển khoản hoặc đã thanh toán. Vui lòng liên hệ shop để hủy.");

            current.trangThai = OrderStatus.DaHuy;
            await StockRestorer.RestoreAsync(db, current.ChiTietDonHangs, ct);
                    await CouponUsage.ReleaseAsync(db, current.maDH, ct);
            OrderTimeline.Add(db, current.maDH, OrderTimelineEvent.DaHuy, "Khách hàng hủy đơn.", "Khách hàng");
            await db.SaveChangesAsync(ct);
            return current;
        }, ConcurrencyMessages.OrderBusy, ct: ct);

        // gửi thông báo sau khi đã commit giao dịch hủy đơn
        await notificationService.NotifyOrderCancelledByCustomerAsync(ToNotification(order), ct);
    }

    private static OrderNotification ToNotification(DonHang order) => new(
        order.maDH,
        order.MaHienThi,
        order.maKH,
        order.tenNguoiNhan,
        order.tongTien,
        order.ngayDat,
        order.trangThai);

    private OrderViewModel Map(DonHang order) => new(
        order.maDH,
        order.ngayDat,
        order.trangThai,
        order.diaChiNhan,
        order.tongTien,
        order.ChiTietDonHangs.Select(x => new OrderItemViewModel(
            x.maTui,
            x.TuiXach?.tenTui ?? "Sản phẩm đã ngừng bán",
            x.TuiXach?.HinhAnhTuis.OrderBy(a => a.thuTu).FirstOrDefault()?.tenHinhAnh,
            x.soLuong,
            x.donGia,
            x.thanhTien)).ToList(),
        order.tenNguoiNhan,
        order.sdtNguoiNhan,
        order.phuongThucThanhToan,
        order.ghiChu,
        order.trangThaiThanhToan,
        PendingPayment.HoldUntil(order.phuongThucThanhToan, order.trangThai, order.trangThaiThanhToan, order.ngayDat, HoldMinutes),
        order.laQuaTang,
        order.goiQua,
        order.phiGoiQua,
        order.anGiaTrenPhieu,
        order.loiNhanThiep,
        order.ngayHenGiao,
        order.khungGioGiao,
        order.phiVanChuyen,
        order.khuVucGiao,
        order.thoiGianGiaoDuKien,
        order.LichSu.OrderBy(x => x.TaoLuc).ThenBy(x => x.Id).Select(x => new OrderTimelineEntry(x.TaoLuc.AddHours(7), x.Loai, x.GhiChu)).ToList(),
        order.XacNhanThongTinLuc);

    public async Task<bool> IsVipAsync(int maKh, CancellationToken ct = default)
    {
        return await db.KhachHangs.AsNoTracking()
        .Where(x => x.maKH == maKh)
        .Select(x => x.isVip)
        .SingleOrDefaultAsync(ct);
    }
}
