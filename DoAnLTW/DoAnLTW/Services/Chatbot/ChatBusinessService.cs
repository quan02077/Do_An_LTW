using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services.Chatbot;

public interface IChatBusinessService
{
    Task<ChatResponse> AnswerAsync(BusinessRoute route, CancellationToken ct = default);
}

public class ChatBusinessService(DbContext_TuiXach db, ICurrentCustomerService current, IOrderService orders,
    ILogger<ChatBusinessService> logger, TimeProvider? timeProvider = null, IConfiguration? configuration = null,
    IStoreSettingsService? storeSettings = null, IShippingFeeService? shippingFees = null) : IChatBusinessService
{
    private static ChatResponse Answer(string intent, string reply, bool staff = false, ChatLink[]? links = null, string[]? suggestions = null) =>
        new(reply, "business", [], staff, intent, links ?? [], suggestions ?? []);
    private static ChatLink Link(string label, string url) => new(label, url);
    private static string Money(decimal amount) => amount.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + "đ";
    private static string Safe(string? value, int max = 80) => VietnameseText.CleanForPrompt(value, max);
    private static readonly ChatLink History = Link("Xem đơn hàng của tôi", "/Orders/History");
    private static readonly ChatLink Tracking = Link("Tra cứu đơn hàng", "/OrderTracking");
    private const string Missing = "Mình không tìm thấy đơn này trong tài khoản của bạn. Nếu đơn đặt hộ, hãy dùng trang Tra cứu đơn hàng.";

    public async Task<ChatResponse> AnswerAsync(BusinessRoute route, CancellationToken ct = default)
    {
        try
        {
            var maKh = await current.GetCustomerIdAsync(ct);
            if (maKh == null) return Answer(route.Intent, "Tài khoản của bạn chưa có hồ sơ khách hàng. Vui lòng liên hệ cửa hàng để được hỗ trợ.", true);
            return route.Intent switch
            {
                "order_detail" => await Detail(maKh.Value, route.OrderId!.Value, false, ct),
                "cancel_order" => route.OrderId.HasValue ? await Detail(maKh.Value, route.OrderId.Value, true, ct) :
                    Answer("cancel_order", "Bạn chỉ có thể hủy đơn Chờ duyệt và chưa báo chuyển khoản hoặc chưa thanh toán tại Lịch sử đơn hàng. Nếu đã báo chuyển khoản, vui lòng liên hệ shop.", false, [History]),
                "my_orders" => await MyOrders(maKh.Value, ct),
                "ask_order_code" => Answer("ask_order_code", "Bạn cho mình mã đơn, ví dụ DH05, để kiểm tra nhé. Bạn cũng có thể xem tất cả đơn hàng của mình.", false, [History], ["Đơn hàng của tôi"]),
                "staff" => Answer("staff", "Mình sẽ chuyển bạn sang chat với nhân viên. Bạn bấm nút 'Chat với nhân viên' nhé.", true),
                "cart" => Answer("cart", "Bạn có thể xem sản phẩm trong giỏ hàng tại trang Giỏ hàng. Mình chỉ hỗ trợ xem và hướng dẫn, không thay đổi giỏ hàng giúp bạn.", false, [Link("Xem giỏ hàng", "/Cart")]),
                "catalog_types" => await CatalogTypes(ct),
                "promotions" => await Promotions(false, ct),
                "discount_code" => await Promotions(true, ct),
                "vip" => Answer("vip", $"Bạn {(await orders.IsVipAsync(maKh.Value, ct) ? "đã là" : "chưa là")} khách VIP. VIP được giảm 5% khi thanh toán; ưu đãi này không cộng dồn với mã giảm giá. Quyền VIP do quản trị viên cấp.", false, [Link("Xem sản phẩm", "/Catalog")]),
                "payment" => Answer("payment", "Cửa hàng hỗ trợ COD và chuyển khoản VietQR. Với chuyển khoản, bạn quét mã VietQR rồi bấm 'Tôi đã chuyển khoản'; hệ thống tự xác nhận khi ngân hàng báo đã nhận đúng số tiền và nội dung chuyển khoản, nếu chưa thấy cập nhật thì nhân viên sẽ đối soát thủ công. " + PendingPayment.Describe(PendingPayment.GetHoldMinutes(configuration)) + " Hiện chưa hỗ trợ Momo, VNPay, thẻ; trả góp chỉ có máy tính tham khảo ở trang sản phẩm.", false, [History]),
                "warranty" => await Warranty(maKh.Value, ct),
                "trade_in" => await TradeIn(ct),
                "installment" => await Installment(ct),
                "bag_finder" => Answer("bag_finder", "Bạn trả lời 4 câu ngắn (dịp, ngân sách, phong cách, đồ cần mang) ở trang Tìm túi hợp bạn, mình sẽ chấm điểm các mẫu còn hàng và nói rõ lý do.", false, [Link("Tìm túi hợp bạn", "/Catalog/Quiz")]),
                "shipping" => await Shipping(route.RawQuery, ct),
                "returns" => await Returns(ct),
                "contact" => await Contact(ct),
                _ => Answer(route.Intent, "Mình chưa có thông tin phù hợp.", true)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Lỗi xử lý chatbot nghiệp vụ, intent {Intent}.", route.Intent);
            return Answer(route.Intent, "Mình chưa kiểm tra được thông tin lúc này. Bạn thử lại sau hoặc chat với nhân viên nhé.", true);
        }
    }

    private async Task<ChatResponse> Detail(int maKh, int id, bool cancel, CancellationToken ct)
    {
        var order = await db.DonHangs.AsNoTracking().Where(x => x.maKH == maKh && x.maDH == id)
            .Include(x => x.ChiTietDonHangs).ThenInclude(x => x.TuiXach).SingleOrDefaultAsync(ct);
        if (order == null) return Answer(cancel ? "cancel_order" : "order_detail", Missing, false, [Tracking]);
        var canCancel = order.trangThai == OrderStatus.ChoDuyet && order.trangThaiThanhToan == PaymentStatus.ChuaThanhToan;
        if (cancel) return Answer("cancel_order", canCancel
            ? $"Đơn {order.MaHienThi} đang Chờ duyệt và chưa thanh toán, bạn có thể hủy tại Lịch sử đơn hàng."
            : $"Đơn {order.MaHienThi} hiện không thể tự hủy. Chỉ đơn Chờ duyệt, chưa báo chuyển khoản hoặc chưa thanh toán mới có thể tự hủy; vui lòng liên hệ shop.", !canCancel, [History]);
        var items = order.ChiTietDonHangs.Take(3).Select(x => Safe(x.TuiXach?.tenTui)).ToArray();
        var next = order.trangThai switch
        {
            OrderStatus.DaHuy => "Đơn đã hủy.",
            OrderStatus.HoanTat => $"Bảo hành đến {ShopInfo.WarrantyUntil(order.ngayDat):dd/MM/yyyy}.",
            OrderStatus.ChoDuyet when order.trangThaiThanhToan == PaymentStatus.ChoXacNhan => "Nhân viên đang xác nhận chuyển khoản.",
            OrderStatus.ChoDuyet when order.phuongThucThanhToan == PaymentMethod.ChuyenKhoan && canCancel => "Bạn có thể thanh toán hoặc hủy đơn trong Lịch sử đơn hàng.",
            OrderStatus.ChoDuyet when canCancel => "Bạn có thể hủy đơn trong Lịch sử đơn hàng.",
            _ => "Bạn có thể theo dõi đơn tại Lịch sử đơn hàng."
        };
        var links = order.trangThai == OrderStatus.ChoDuyet && order.phuongThucThanhToan == PaymentMethod.ChuyenKhoan && canCancel
            ? new[] { History, Link("Thanh toán", $"/Orders/Payment/{id}") } : [History];
        return Answer("order_detail", $"{order.MaHienThi} đặt ngày {order.ngayDat:dd/MM/yyyy}: {Safe(order.trangThai)}, {Money(order.tongTien)}.\nThanh toán: {PaymentMethod.GetLabel(order.phuongThucThanhToan)} — {PaymentStatus.GetLabel(order.trangThaiThanhToan)}.\n{order.ChiTietDonHangs.Count} mặt hàng: {string.Join(", ", items)}.\n{next}", false, links, ["Hủy đơn thế nào?", "Bảo hành thế nào?"]);
    }

    private async Task<ChatResponse> MyOrders(int maKh, CancellationToken ct)
    {
        var list = await db.DonHangs.AsNoTracking().Where(x => x.maKH == maKh).OrderByDescending(x => x.ngayDat)
            .ThenByDescending(x => x.maDH).Take(5).ToListAsync(ct);
        return list.Count == 0
            ? Answer("my_orders", "Bạn chưa có đơn hàng nào. Hãy khám phá các mẫu túi của cửa hàng nhé.", false, [Link("Xem sản phẩm", "/Catalog")])
            : Answer("my_orders", "Đơn hàng gần đây của bạn:\n" + string.Join("\n", list.Select(x => $"{x.MaHienThi} — {x.ngayDat:dd/MM/yyyy} — {Safe(x.trangThai)} — {Money(x.tongTien)}")), false, [History], [$"Kiểm tra đơn {list[0].MaHienThi}"]);
    }

    private async Task<ChatResponse> CatalogTypes(CancellationToken ct)
    {
        var names = await db.LoaiTuis.AsNoTracking().Where(x => x.TuiXachs.Any()).OrderBy(x => x.tenLoai)
            .Select(x => x.tenLoai).Take(10).ToListAsync(ct);
        var link = Link("Xem sản phẩm", "/Catalog");
        if (names.Count == 0) return Answer("catalog_types", "Hiện mình chưa có dữ liệu loại sản phẩm để trả lời. Bạn xem danh mục sản phẩm hoặc chat với nhân viên nhé.", true, [link]);
        var clutch = names.FirstOrDefault(x => VietnameseText.Normalize(x) == "clutch");
        var hint = clutch == null ? "" : $" Trong đó {Safe(clutch, 40)} là dạng ví cầm tay, bạn có thể xem thử.";
        return Answer("catalog_types", $"Shop chuyên bán túi xách; hiện chưa có dòng ví riêng trong danh mục. Các loại đang bán: {string.Join(", ", names.Select(x => Safe(x, 40)))}.{hint}", false, [link],
            clutch == null ? null : [$"Xem {Safe(clutch, 40)}"]);
    }

    private async Task<ChatResponse> Promotions(bool codes, CancellationToken ct)
    {
        var today = VietnamTime.GetNow(timeProvider).Date;
        var query = db.KhuyenMais.AsNoTracking().Where(x => x.trangThai && x.ngayBatDau.Date <= today && x.ngayKetThuc.Date >= today);
        if (codes) query = query.Where(x => x.maGiamGia != null && x.maGiamGia.Trim() != "");
        var campaigns = await query
            .OrderBy(x => x.ngayKetThuc).Take(5).ToListAsync(ct);
        var lines = campaigns.Select(x => $"{Safe(x.tenKM)}: giảm {x.phanTramGiam:0}%, đến {x.ngayKetThuc:dd/MM/yyyy}" + (string.IsNullOrWhiteSpace(x.maGiamGia) ? "" : $", mã {Safe(x.maGiamGia, 30)}"));
        if (codes)
        {
            var codeLines = campaigns.Where(x => !string.IsNullOrWhiteSpace(x.maGiamGia)).Select(x => $"{Safe(x.maGiamGia, 30)}: giảm {x.phanTramGiam:0}%, đến {x.ngayKetThuc:dd/MM/yyyy}");
            var intro = "Mã giảm giá không cộng dồn với ưu đãi VIP hoặc sản phẩm đang khuyến mãi. Mã SINHNHAT dùng trong tháng sinh nhật đã lưu, một lần mỗi năm. Mã chiến dịch chỉ dùng khi còn hiệu lực, mỗi khách một lần.";
            return Answer("discount_code", intro + (codeLines.Any() ? "\nMã hiện có:\n" + string.Join("\n", codeLines) : "\nHiện chưa có mã chiến dịch đang hoạt động."), false, [Link("Xem sản phẩm", "/Catalog")]);
        }
        return Answer("promotions", campaigns.Count == 0 ? "Hiện chưa có chương trình khuyến mãi đang chạy." : "Khuyến mãi đang chạy:\n" + string.Join("\n", lines), false, [Link("Xem Flash Sale", "/FlashSale")]);
    }

    private async Task<ChatResponse> Warranty(int maKh, CancellationToken ct)
    {
        var settings = storeSettings is not null ? await storeSettings.GetAsync(ct) : null;
        var hotline = settings?.Hotline ?? ShopInfo.Hotline;
        var latest = await db.SerialTuis.AsNoTracking().Where(x => x.DonHang.maKH == maKh)
            .OrderByDescending(x => x.NgayBan).Select(x => new { x.MaDH, x.HanBaoHanh }).FirstOrDefaultAsync(ct);
        var personal = latest is null ? "" : $"\nĐơn DH{latest.MaDH:D2} có serial bảo hành đến {latest.HanBaoHanh:dd/MM/yyyy}.";
        return Answer("warranty", $"Bảo hành điện tử {settings?.WarrantyMonths ?? 12} tháng, cấp serial khi đơn Hoàn tất. Hotline: {hotline}.{personal}", false,
            [Link("Tra cứu bảo hành", "/Warranty"), History]);
    }

    // trả lời từ bảng giá thu cũ trong CSDL, không để mô hình ngôn ngữ tự nghĩ ra số tiền
    private async Task<ChatResponse> TradeIn(CancellationToken ct)
    {
        var prices = await db.BangGiaThuCus.AsNoTracking().OrderBy(x => x.Hang).ThenBy(x => x.TinhTrang).ToListAsync(ct);
        var table = prices.Count == 0 ? "Cửa hàng chưa công bố bảng giá thu." :
            string.Join("; ", prices.GroupBy(x => x.Hang).Select(g => $"{g.Key}: " + string.Join(", ", g.Select(x => $"loại {x.TinhTrang} {Money(x.GiaThu)}"))));
        return Answer("trade_in", $"Cửa hàng thu túi cũ đổi mới. Giá ước tính theo hạng và tình trạng (A rất mới, B dùng nhẹ, C cũ): {table}. Giá thật do cửa hàng chốt sau khi xem ảnh, sau đó bạn nhận mã giảm giá dùng một lần.", false,
            [Link("Gửi yêu cầu thu cũ", "/TradeIn/Create"), Link("Yêu cầu thu cũ của tôi", "/TradeIn")]);
    }

    private async Task<ChatResponse> Installment(CancellationToken ct)
    {
        var plans = await db.GoiTraGops.AsNoTracking().Where(x => x.KichHoat).OrderBy(x => x.SoThang).ToListAsync(ct);
        var text = plans.Count == 0 ? "Hiện chưa có gói trả góp tham khảo." :
            string.Join("; ", plans.Select(x => $"{x.SoThang} tháng (lãi {x.LaiSuatNamPhanTram:0.##}%/năm, phí {x.PhiPhanTram:0.##}%)"));
        return Answer("installment", $"Với sản phẩm từ {Money(InstallmentService.MinPrice)}, trang chi tiết có máy tính trả góp tham khảo: {text}. Đây chỉ là tham khảo, cửa hàng chưa nhận thanh toán trả góp trực tuyến.", false, [Link("Xem sản phẩm", "/Catalog")]);
    }

    private async Task<ChatResponse> Returns(CancellationToken ct)
    {
        var hotline = storeSettings is not null ? (await storeSettings.GetAsync(ct)).Hotline : ShopInfo.Hotline;
        return Answer("returns", $"{ShopInfo.ReturnsContact} {hotline}. Nhân viên sẽ tư vấn điều kiện đổi trả cụ thể cho bạn.", true);
    }

    private async Task<ChatResponse> Contact(CancellationToken ct)
    {
        if (storeSettings is null)
            return Answer("contact", $"Bạn có thể liên hệ Hotline {ShopInfo.Hotline}. Mình chưa có địa chỉ và giờ mở cửa để cung cấp chính xác.", true);
        var s = await storeSettings.GetAsync(ct);
        var emailPart = string.IsNullOrWhiteSpace(s.Email) ? "" : $"\nEmail: {Safe(s.Email, 100)}";
        return Answer("contact",
            $"Thông tin liên hệ Basau Bags:\nHotline: {Safe(s.Hotline, 60)}\nĐịa chỉ: {Safe(s.Address, 200)}\nGiờ mở cửa: {Safe(s.OpeningHours, 120)}{emailPart}",
            false, [Link("Xem sản phẩm", "/Catalog")]);
    }

    private async Task<ChatResponse> Shipping(string? rawQuery, CancellationToken ct)
    {
        if (shippingFees is null)
            return Answer("shipping", "Mình chưa có dữ liệu phí hoặc thời gian giao hàng chính xác. Nhân viên sẽ hỗ trợ bạn kiểm tra theo địa chỉ nhận hàng.", true);

        var zones = await shippingFees.GetActiveZonesAsync(ct);
        if (zones.Count == 0)
            return Answer("shipping", "Bảng phí vận chuyển hiện đang cập nhật. Nhân viên sẽ hỗ trợ bạn kiểm tra theo địa chỉ nhận hàng.", true);

        var threshold = storeSettings is not null
            ? (await storeSettings.GetAsync(ct)).FreeShippingThreshold
            : StoreSettingKeys.DefaultFreeShippingThreshold;

        var freeNote = threshold > 0 ? $"Miễn phí vận chuyển cho đơn từ {Money(threshold)}." : "";

        if (!string.IsNullOrWhiteSpace(rawQuery))
        {
            var matched = zones.FirstOrDefault(z =>
                (!string.IsNullOrWhiteSpace(z.QuanHuyen) && rawQuery.Contains(VietnameseText.Normalize(z.QuanHuyen), StringComparison.Ordinal)) ||
                (string.IsNullOrWhiteSpace(z.QuanHuyen) && rawQuery.Contains(VietnameseText.Normalize(z.TinhThanh), StringComparison.Ordinal)));
            if (matched is not null)
            {
                var zoneFree = matched.NguongMienPhi ?? threshold;
                var zoneFreeText = zoneFree > 0 ? $" Miễn phí cho đơn từ {Money(zoneFree)}." : "";
                return Answer("shipping",
                    $"Phí vận chuyển khu vực {Safe(matched.NhanHienThi, 80)}: {Money(matched.PhiShip)}, thời gian giao dự kiến: {Safe(matched.ThoiGianGiaoDuKien, 60)}.{zoneFreeText}",
                    false, [Link("Xem sản phẩm", "/Catalog")]);
            }
        }

        var grouped = zones
            .GroupBy(z => z.TenKhuVuc)
            .Take(5)
            .Select(g =>
            {
                var first = g.First();
                var minFee = g.Min(x => x.PhiShip);
                var maxFee = g.Max(x => x.PhiShip);
                var feeText = minFee == maxFee ? Money(minFee) : $"{Money(minFee)} – {Money(maxFee)}";
                return $"- {Safe(g.Key, 60)}: {feeText} ({Safe(first.ThoiGianGiaoDuKien, 40)})";
            });

        return Answer("shipping",
            $"Bảng phí vận chuyển hiện tại:\n{string.Join("\n", grouped)}\n{freeNote}".Trim(),
            false, [Link("Xem sản phẩm", "/Catalog")]);
    }
}
