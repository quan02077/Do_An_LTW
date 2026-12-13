using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DoAnLTW.Controllers;

public class OrderTrackingController(IOrderTrackingService trackingService) : Controller
{
    // GET: /OrderTracking
    // Hỗ trợ truyền query string ?maDon=...&sdt=... từ link hoặc email
    [HttpGet]
    [EnableRateLimiting("order-tracking")]
    public async Task<IActionResult> Index(string? maDon, string? sdt, CancellationToken ct = default)
    {
        var model = new OrderTrackingIndexViewModel();

        // Tham số có mặt (kể cả chỉ toàn khoảng trắng) = người dùng đã tra cứu; rate limit tính lượt giống vậy.
        var maDonTrim = maDon?.Trim() ?? "";
        var sdtTrim = sdt?.Trim() ?? "";
        if (!string.IsNullOrEmpty(maDon) || !string.IsNullOrEmpty(sdt))
        {
            model.Form.MaDonHang = maDonTrim;
            model.Form.SoDienThoai = sdtTrim;
            model.HasSearched = true;
            if (maDonTrim.Length == 0 || sdtTrim.Length == 0)
            {
                model.ErrorMessage = "Vui lòng nhập đầy đủ mã đơn hàng và số điện thoại.";
                return View(model);
            }
            if (!Validator.TryValidateObject(model.Form, new ValidationContext(model.Form), new List<ValidationResult>(), true))
            {
                model.ErrorMessage = "Mã đơn hàng hoặc số điện thoại không hợp lệ.";
                return View(model);
            }
            model.Result = await trackingService.TrackOrderAsync(model.Form, ct);

            if (model.Result == null)
            {
                model.ErrorMessage = "Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn và số điện thoại nhận hàng.";
            }
        }

        return View(model);
    }

    // POST: /OrderTracking
    // Nhận dữ liệu submit từ form tìm kiếm
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("order-tracking")]
    public async Task<IActionResult> Index(OrderTrackingSearchViewModel form, CancellationToken ct = default)
    {
        var model = new OrderTrackingIndexViewModel
        {
            Form = form,
            HasSearched = true
        };

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.Result = await trackingService.TrackOrderAsync(form, ct);

        if (model.Result == null)
        {
            model.ErrorMessage = "Không tìm thấy thông tin đơn hàng hoặc số điện thoại không khớp với dữ liệu đã lưu. Vui lòng kiểm tra lại.";
        }

        return View(model);
    }
}
