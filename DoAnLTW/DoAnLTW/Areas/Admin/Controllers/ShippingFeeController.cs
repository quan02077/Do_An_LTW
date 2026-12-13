using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ShippingFeeController(IShippingFeeService shippingFees) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(int? editId, CancellationToken ct)
    {
        var zones = await shippingFees.GetAllZonesAsync(ct);
        ViewBag.Zones = zones;
        if (editId.HasValue)
        {
            var z = zones.FirstOrDefault(x => x.Id == editId.Value);
            if (z is not null)
            {
                return View(new ShippingZoneEditModel
                {
                    Id = z.Id,
                    MaKhuVuc = z.MaKhuVuc,
                    TenKhuVuc = z.TenKhuVuc,
                    TinhThanh = z.TinhThanh,
                    QuanHuyen = z.QuanHuyen,
                    PhiShip = z.PhiShip,
                    NguongMienPhi = z.NguongMienPhi,
                    ThoiGianGiaoDuKien = z.ThoiGianGiaoDuKien,
                    HoatDong = z.HoatDong,
                    ThuTu = z.ThuTu
                });
            }
        }
        return View(new ShippingZoneEditModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ShippingZoneEditModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Zones = await shippingFees.GetAllZonesAsync(ct);
            return View(nameof(Index), model);
        }

        try
        {
            await shippingFees.SaveAsync(model, ct);
            TempData["ShippingSuccess"] = model.Id > 0 ? "Đã cập nhật khu vực vận chuyển." : "Đã thêm khu vực vận chuyển mới.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Zones = await shippingFees.GetAllZonesAsync(ct);
            return View(nameof(Index), model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await shippingFees.DeleteAsync(id, ct);
            TempData["ShippingSuccess"] = "Đã xóa khu vực vận chuyển.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
        {
            TempData["ShippingError"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
