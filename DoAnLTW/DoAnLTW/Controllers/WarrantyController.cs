using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Data;
using DoAnLTW.Infrastructure;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DoAnLTW.Controllers;

public sealed class WarrantyController(DbContext_TuiXach db, ICurrentCustomerService currentCustomer,
    IOrderTrackingService tracking, IOptions<StoreSettings> settings, TimeProvider? timeProvider = null) : Controller
{
    private const string LookupFailure = "Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn và số điện thoại nhận hàng.";
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("warranty-lookup")]
    public async Task<IActionResult> Index(string? maDon, string? sdt, CancellationToken ct)
    {
        var cleanCode = maDon?.Trim() ?? string.Empty;
        var cleanPhone = sdt?.Trim() ?? string.Empty;

        if (cleanCode.Length == 0 || cleanCode.Length > 20 || cleanPhone.Length == 0 || cleanPhone.Length > 20)
        {
            ViewData["MaDon"] = cleanCode.Length > 20 ? cleanCode[..20] : cleanCode;
            ViewData["Sdt"] = cleanPhone.Length > 20 ? cleanPhone[..20] : cleanPhone;
            ViewBag.Message = LookupFailure;
            return View();
        }

        var request = new OrderTrackingSearchViewModel { MaDonHang = cleanCode, SoDienThoai = cleanPhone };
        var match = await tracking.TrackOrderAsync(request, ct);
        if (match is null)
        {
            ViewData["MaDon"] = cleanCode;
            ViewData["Sdt"] = cleanPhone;
            ViewBag.Message = LookupFailure;
            return View();
        }
        return View(BuildResult(match.MaDH, match.NgayDat, match.TrangThai,
            match.ChiTietDonHangs.Select(x => (x.TenTui, x.SoLuong))));
    }

    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> MyOrder(int id, CancellationToken ct)
    {
        var customerId = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        var order = await db.DonHangs.AsNoTracking().Where(x => x.maDH == id && x.maKH == customerId)
            .Include(x => x.ChiTietDonHangs).ThenInclude(x => x.TuiXach).SingleOrDefaultAsync(ct);
        if (order is null) return NotFound();
        return View(BuildResult(order.maDH, order.ngayDat, order.trangThai,
            order.ChiTietDonHangs.Select(x => (x.TuiXach?.tenTui ?? "Sản phẩm", x.soLuong))));
    }

    private WarrantyResult BuildResult(int id, DateTime ordered, string status, IEnumerable<(string Product, int Quantity)> lines)
    {
        var coverage = WarrantyDuration.Calculate(ordered, settings.Value.WarrantyMonths, status, timeProvider);
        if (coverage is null) return new(id, false, [], status);
        var items = lines.Select(x => new WarrantyItem(x.Product, x.Quantity, ordered, coverage.Expires, coverage.Active, coverage.RemainingText)).ToList();
        return new(id, true, items, status);
    }

    public sealed record WarrantyItem(string Product, int Quantity, DateTime Ordered, DateTime Expires, bool Active, string RemainingText);
    public sealed record WarrantyResult(int OrderId, bool Eligible, IReadOnlyList<WarrantyItem> Items, string OrderStatus = "");
}
