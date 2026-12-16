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
    IOrderTrackingService tracking, IOptions<StoreSettings> settings) : Controller
{
    private const string LookupFailure = "Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn và số điện thoại nhận hàng.";
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("warranty-lookup")]
    public async Task<IActionResult> Index(string? maDon, string? sdt, CancellationToken ct)
    {
        var request = new OrderTrackingSearchViewModel { MaDonHang = maDon?.Trim() ?? "", SoDienThoai = sdt?.Trim() ?? "" };
        var match = await tracking.TrackOrderAsync(request, ct);
        if (match is null)
        {
            ViewBag.Message = LookupFailure;
            return View();
        }
        return View(BuildResult(match.MaDH, match.NgayDat, match.TrangThai,
            match.ChiTietDonHangs.Select(x => new WarrantyItem(x.TenTui, x.SoLuong, match.NgayDat,
                match.NgayDat.AddMonths(settings.Value.WarrantyMonths), match.NgayDat.AddMonths(settings.Value.WarrantyMonths) >= VietnamTime.Now)).ToList()));
    }

    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> MyOrder(int id, CancellationToken ct)
    {
        var customerId = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        var order = await db.DonHangs.AsNoTracking().Where(x => x.maDH == id && x.maKH == customerId)
            .Include(x => x.ChiTietDonHangs).ThenInclude(x => x.TuiXach).SingleOrDefaultAsync(ct);
        if (order is null) return NotFound();
        var expiry = order.ngayDat.AddMonths(settings.Value.WarrantyMonths);
        return View(BuildResult(order.maDH, order.ngayDat, order.trangThai,
            order.ChiTietDonHangs.Select(x => new WarrantyItem(x.TuiXach?.tenTui ?? "Sản phẩm", x.soLuong,
                order.ngayDat, expiry, expiry >= VietnamTime.Now)).ToList()));
    }

    private static WarrantyResult BuildResult(int id, DateTime ordered, string status, IReadOnlyList<WarrantyItem> items) =>
        new(id, status == OrderStatus.HoanTat, items);

    public sealed record WarrantyItem(string Product, int Quantity, DateTime Ordered, DateTime Expires, bool Active);
    public sealed record WarrantyResult(int OrderId, bool Eligible, IReadOnlyList<WarrantyItem> Items);
}
