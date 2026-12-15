using DoAnLTW.Areas.Admin.Services;
using Microsoft.AspNetCore.Mvc;
using DoAnLTW.Models;
using Microsoft.AspNetCore.Authorization;

namespace DoAnLTW.Areas.Admin.Controllers
{
    public class AdminOrderController(IAdminOrderService orderService) : AdminBaseController
    {
        // 1. Danh sách đơn hàng
        // GET: /Admin/AdminOrder?keyword=...&trangThai=...
        public async Task<IActionResult> Index(string? keyword, string? trangThai, CancellationToken cancellationToken, int page = 1)
        {
            var model = await orderService.GetAllAsync(keyword, trangThai, cancellationToken, page);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Export(string? keyword, string? trangThai, CancellationToken cancellationToken)
        {
            var bytes = await orderService.ExportCsvAsync(keyword, trangThai, cancellationToken);
            return File(bytes, "text/csv; charset=utf-8", "don-hang.csv");
        }

        // 2. Chi tiết đơn hàng
        public async Task<IActionResult> Detail(int id, CancellationToken cancellationToken)
        {
            var model = await orderService.GetByIdAsync(id, cancellationToken);
            if (model == null) return NotFound();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> PrintSlip(int id, CancellationToken cancellationToken)
        {
            var model = await orderService.GetByIdAsync(id, cancellationToken);
            if (model == null) return NotFound();
            var slip = new DoAnLTW.ViewModels.OrderTrackingResultViewModel
            {
                MaDH = model.MaDH,
                NgayDat = model.NgayDat,
                TrangThai = model.TrangThai,
                TenNguoiNhan = string.IsNullOrWhiteSpace(model.TenNguoiNhan) ? model.TenKH : model.TenNguoiNhan,
                SdtNguoiNhan = string.IsNullOrWhiteSpace(model.SdtNguoiNhan) ? model.SDT : model.SdtNguoiNhan,
                DiaChiNhan = model.DiaChiNhan,
                PhuongThucThanhToan = model.PhuongThucThanhToan,
                TrangThaiThanhToan = model.TrangThaiThanhToan,
                TongTien = model.TongTien,
                GhiChu = model.GhiChu,
                LaQuaTang = model.LaQuaTang,
                GoiQua = model.GoiQua,
                PhiGoiQua = model.PhiGoiQua,
                AnGiaTrenPhieu = model.AnGiaTrenPhieu,
                LoiNhanThiep = model.LoiNhanThiep,
                NgayHenGiao = model.NgayHenGiao,
                KhungGioGiao = model.KhungGioGiao,
                PhiVanChuyen = model.PhiVanChuyen,
                KhuVucGiao = model.KhuVucGiao,
                ThoiGianGiaoDuKien = model.ThoiGianGiaoDuKien,
                ChiTietDonHangs = model.ChiTietDonHangs.Select(i => new DoAnLTW.ViewModels.OrderTrackingItemViewModel
                {
                    MaTui = i.MaTui,
                    TenTui = i.TenTui,
                    HinhAnh = i.HinhAnh,
                    SoLuong = i.SoLuong,
                    DonGia = i.DonGia,
                    ThanhTien = i.ThanhTien
                }).ToList()
            };
            return View("~/Views/Orders/PrintSlip.cshtml", slip);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int id, CancellationToken ct)
        {
            var result = await orderService.ConfirmPaymentAsync(id, ct);
            if (result.Success)
                TempData["Success"] = $"Đã ghi nhận thanh toán cho đơn DH{id:D2}.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Detail), new { id });
        }

        // 3. Cập nhật trạng thái đơn hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string trangThai, CancellationToken cancellationToken)
        {
            var result = await orderService.UpdateStatusAsync(id, trangThai ?? string.Empty, cancellationToken);
            if (!result.Success)
            {
                // hiển thị lý do cụ thể (ví dụ: đơn đã hủy thì không giao lại được)
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Detail), new { id });
            }

            TempData["Success"] = $"Đã cập nhật trạng thái đơn hàng #DH{id:D2} thành '{trangThai}'.";
            return RedirectToAction(nameof(Detail), new { id });
        }
    }
}
