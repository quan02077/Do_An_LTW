using DoAnLTW.Filters;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[Authorize]
[KhachHangOnly]
public class OrdersController(
    ICartService cartService,
    IOrderService orderService,
    ICurrentCustomerService currentCustomer,
    IVietQrService? vietQrService = null,
    IStoreSettingsService? storeSettings = null,
    IShippingFeeService? shippingFeeService = null,
    IAddressBookService? addressBook = null) : Controller
{
    [HttpGet]
    // GET: /Orders/Checkout?selected=1&selected=4 (danh sách sản phẩm khách tick chọn trong giỏ)
    public async Task<IActionResult> Checkout(List<int>? selected, CancellationToken ct)
    {
        var maKh = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        var cart = await cartService.GetAsync(maKh, ct);
        if (cart.Items.Count == 0)
        {
            TempData["CartError"] = "Giỏ hàng đang trống.";
            return RedirectToAction("Index", "Cart");
        }

        // chỉ giữ mã túi thật sự có trong giỏ (bỏ qua mã lạ do sửa URL)
        var selectedCart = cart.Only(selected ?? []);
        if (selectedCart.Items.Count == 0)
        {
            TempData["CartError"] = "Vui lòng chọn ít nhất một sản phẩm để thanh toán.";
            return RedirectToAction("Index", "Cart");
        }

        var form = await orderService.GetCheckoutDefaultsAsync(maKh, selectedCart.Items.Select(x => x.MaTui), ct);
        var savedAddresses = addressBook is not null ? await addressBook.ListAsync(maKh, ct) : [];
        ViewBag.SavedAddresses = savedAddresses;
        if (savedAddresses.FirstOrDefault(x => x.MacDinh) is { } def) // địa chỉ mặc định điền sẵn vào form
        {
            form.TenNguoiNhan = def.TenNguoiNhan; form.SdtNguoiNhan = def.Sdt; form.DiaChiNhan = def.DiaChi;
        }
        var isVip = await orderService.IsVipAsync(maKh, ct);
        // khóa chống đặt trùng + giá khách đang thấy (để phát hiện giá đổi trước khi bấm Đặt hàng)
        form.KhoaDatHang = Guid.NewGuid();
        form.TongTamTinhDaXem = selectedCart.TongTien;
        form.DaXemUuDaiVip = isVip;
        var cfg = storeSettings is not null ? await storeSettings.GetAsync(ct) : null;
        var giftFee = cfg?.GiftWrapFee ?? StoreSettingKeys.DefaultGiftWrapFee;
        var freeShipThreshold = cfg?.FreeShippingThreshold ?? StoreSettingKeys.DefaultFreeShippingThreshold;
        var zones = shippingFeeService is not null ? await shippingFeeService.GetActiveZonesAsync(ct) : [];
        return View(new CheckoutPageViewModel(selectedCart, form, isVip, giftFee, zones, freeShipThreshold));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout([Bind(Prefix = "Checkout")] CheckoutViewModel request, CancellationToken ct)
    {
        var maKh = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        if (!ModelState.IsValid)
        {
            return await CheckoutViewAsync(maKh, request, ct);
        }

        try
        {
            var order = await orderService.CheckoutAsync(maKh, request, ct);
            TempData["OrderSuccess"] = $"Đã tạo đơn hàng #{order.MaHienThi}.";
            if (order.PhuongThucThanhToan == PaymentMethod.ChuyenKhoan &&
                order.TrangThai == OrderStatus.ChoDuyet &&
                order.TrangThaiThanhToan == Constants.PaymentStatus.ChuaThanhToan)
                return RedirectToAction(nameof(Payment), new { id = order.MaDonHang });

            return RedirectToAction(nameof(History));
        }
        catch (PriceChangedException ex)
        {
            // hiện lại trang với giá mới: khách xem số mới rồi bấm đặt lần nữa (giữ nguyên lựa chọn và khóa đặt hàng).
            ModelState.AddModelError(string.Empty, ex.Message);
            ModelState.Remove("Checkout.TongTamTinhDaXem");
            ModelState.Remove("Checkout.DaXemUuDaiVip");
            return await CheckoutViewAsync(maKh, request, ct, refreshSeenPrice: true);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return await CheckoutViewAsync(maKh, request, ct);
        }
    }

    // hiển thị lại trang thanh toán với đúng các sản phẩm đã chọn và dữ liệu khách vừa nhập
    private async Task<IActionResult> CheckoutViewAsync(int maKh, CheckoutViewModel request, CancellationToken ct, bool refreshSeenPrice = false)
    {
        ViewBag.SavedAddresses = addressBook is not null ? await addressBook.ListAsync(maKh, ct) : [];
        var cart = await cartService.GetAsync(maKh, ct);
        var isVip = await orderService.IsVipAsync(maKh, ct);
        var selected = cart.Only(request.SelectedMaTui);
        if (refreshSeenPrice)
        {
            request.TongTamTinhDaXem = selected.TongTien;
            request.DaXemUuDaiVip = isVip;
        }
        var cfg = storeSettings is not null ? await storeSettings.GetAsync(ct) : null;
        var giftFee = cfg?.GiftWrapFee ?? StoreSettingKeys.DefaultGiftWrapFee;
        var freeShipThreshold = cfg?.FreeShippingThreshold ?? StoreSettingKeys.DefaultFreeShippingThreshold;
        var zones = shippingFeeService is not null ? await shippingFeeService.GetActiveZonesAsync(ct) : [];
        return View(nameof(Checkout), new CheckoutPageViewModel(selected, request, isVip, giftFee, zones, freeShipThreshold));
    }

    [HttpGet]
    public async Task<IActionResult> History(CancellationToken ct) =>
        View(await orderService.GetHistoryAsync(await currentCustomer.GetRequiredCustomerIdAsync(ct), ct));

    [HttpGet]
    public async Task<IActionResult> PrintSlip(int id, CancellationToken ct)
    {
        var maKh = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        var order = await orderService.GetByIdAsync(maKh, id, ct);
        if (order is null) return NotFound();
        return View("~/Views/Orders/PrintSlip.cshtml", order.ToTrackingResult());
    }

    [HttpGet]
    public async Task<IActionResult> Payment(int id, CancellationToken ct)
    {
        var maKh = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        var model = await orderService.GetPaymentAsync(maKh, id, ct);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpGet("/Orders/PaymentQr/{maDH:int}")]
    public async Task<IActionResult> PaymentQr(int maDH, CancellationToken ct)
    {
        if (vietQrService is null) return NotFound();

        var maKh = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        var model = await orderService.GetPaymentAsync(maKh, maDH, ct);
        if (model is null || !PaymentViewModel.SoTienHopLe(model.TongTien))
            return NotFound();

        var png = await vietQrService.GetPaymentQrPngAsync(model, ct);
        if (png is null || png.Length == 0)
            return NotFound();

        Response.Headers.CacheControl = "private, max-age=300";
        return File(png, "image/png");
    }

    [HttpGet("/Orders/PaymentStatus/{maDH:int}")]
    public async Task<IActionResult> PaymentStatus(int maDH, CancellationToken ct)
    {
        var maKh = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        var status = await orderService.GetPaymentStatusAsync(maKh, maDH, ct);
        if (status is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        return Json(status);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmTransferred(int id, [FromForm] bool xacNhanDaChuyen, CancellationToken ct)
    {
        if (!xacNhanDaChuyen)
        {
            TempData["OrderError"] = "Chưa gửi thông báo chuyển khoản. Bạn có thể mở lại mã QR trong lịch sử đơn.";
            return RedirectToAction(nameof(History));
        }

        var maKh = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        try
        {
            await orderService.ConfirmTransferredAsync(maKh, id, ct);
            TempData["OrderSuccess"] = "Đã báo chuyển khoản. Shop sẽ kiểm tra giao dịch.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["OrderError"] = ex.Message;
        }
        return RedirectToAction(nameof(History));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int maDh, CancellationToken ct)
    {
        try
        {
            await orderService.CancelAsync(await currentCustomer.GetRequiredCustomerIdAsync(ct), maDh, ct);
            TempData["OrderSuccess"] = "Đã hủy đơn hàng và hoàn lại tồn kho.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
        {
            TempData["OrderError"] = ex.Message;
        }

        return RedirectToAction(nameof(History));
    }
}
