using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Controllers;

public sealed class WarrantyController(DbContext_TuiXach db, ICurrentCustomerService currentCustomer) : Controller
{
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("warranty-lookup")]
    public async Task<IActionResult> Index(string? serial, CancellationToken ct)
    {
        serial = serial?.Trim().ToUpperInvariant();
        if (serial is null || serial.Length != 32 || !serial.All(Uri.IsHexDigit))
        {
            ViewBag.Message = "Mã serial không hợp lệ.";
            return View();
        }
        var item = await db.SerialTuis.AsNoTracking().Where(x => x.MaSerial == serial)
            .Select(x => new { x.MaSerial, x.HanBaoHanh, x.TuiXach.tenTui }).SingleOrDefaultAsync(ct);
        ViewBag.Message = item is null ? "Không tìm thấy mã bảo hành." :
            item.HanBaoHanh >= VietnamTime.Now
                ? $"{item.tenTui}: còn bảo hành đến {item.HanBaoHanh:dd/MM/yyyy}."
                : $"{item.tenTui}: đã hết bảo hành ngày {item.HanBaoHanh:dd/MM/yyyy}.";
        return View();
    }

    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> MyOrder(int id, CancellationToken ct)
    {
        var customerId = await currentCustomer.GetRequiredCustomerIdAsync(ct);
        if (!await db.DonHangs.AnyAsync(x => x.maDH == id && x.maKH == customerId, ct)) return NotFound();
        var items = await db.SerialTuis.AsNoTracking().Where(x => x.MaDH == id)
            .OrderBy(x => x.MaTui).ThenBy(x => x.ThuTu)
            .Select(x => new WarrantyItem(x.TuiXach.tenTui, x.MaSerial, x.HanBaoHanh)).ToListAsync(ct);
        return View(items);
    }

    public sealed record WarrantyItem(string Product, string Serial, DateTime Expires);
}
