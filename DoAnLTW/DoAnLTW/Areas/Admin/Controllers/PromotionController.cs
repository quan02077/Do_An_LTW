using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers
{
    public class PromotionController(IPromotionService promotionService, DoAnLTW.Services.IVietnamHolidayService holidays, TimeProvider? timeProvider = null) : AdminBaseController
    {
        [HttpGet]
        public async Task<IActionResult> Holidays(int year, CancellationToken cancellationToken)
        {
            var dates = await holidays.GetAsync(year, cancellationToken);
            return Json(dates.Select(x => new { date = x.Date.ToString("yyyy-MM-dd"), name = x.Name }));
        }

        // 1. Danh sách khuyến mãi
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var promotions = await promotionService.GetAllAsync(cancellationToken);
            return View(promotions);
        }

        // 2. Thêm mới khuyến mãi
        public async Task<IActionResult> Add(CancellationToken cancellationToken)
        {
            var today = VietnamTime.GetNow(timeProvider).Date;
            var model = new PromotionFormViewModel
            {
                NgayBatDau = today,
                NgayKetThuc = today.AddMonths(1),
                TrangThai = true
            };
            await promotionService.PopulateProductOptionsAsync(model, cancellationToken);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(PromotionFormViewModel model, CancellationToken cancellationToken)
        {
            if (model.NgayKetThuc < model.NgayBatDau)
            {
                ModelState.AddModelError(nameof(model.NgayKetThuc), "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
            }

            if (!ModelState.IsValid)
            {
                // danh sách checkbox không được gửi lên từ form -> nạp lại, giữ nguyên các ô đã tick
                await promotionService.PopulateProductOptionsAsync(model, cancellationToken);
                return View(model);
            }

            int soSanPham;
            try { soSanPham = await promotionService.AddAsync(model, cancellationToken); }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.MaGiamGia), ex.Message);
                await promotionService.PopulateProductOptionsAsync(model, cancellationToken);
                return View(model);
            }
            TempData["Success"] = $"Đã thêm khuyến mãi '{model.TenKM}' cho {soSanPham} sản phẩm.";
            return RedirectToAction(nameof(Index));
        }

        // 3. Chỉnh sửa khuyến mãi
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var model = await promotionService.GetByIdAsync(id, cancellationToken);
            if (model == null) return NotFound();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PromotionFormViewModel model, CancellationToken cancellationToken)
        {
            if (model.NgayKetThuc < model.NgayBatDau)
            {
                ModelState.AddModelError(nameof(model.NgayKetThuc), "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
            }

            if (!ModelState.IsValid)
            {
                await promotionService.PopulateProductOptionsAsync(model, cancellationToken);
                return View(model);
            }

            int? soSanPham;
            try { soSanPham = await promotionService.UpdateAsync(id, model, cancellationToken); }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.MaGiamGia), ex.Message);
                await promotionService.PopulateProductOptionsAsync(model, cancellationToken);
                return View(model);
            }
            if (soSanPham == null) return NotFound();

            TempData["Success"] = $"Đã cập nhật khuyến mãi '{model.TenKM}' ({soSanPham} sản phẩm áp dụng).";
            return RedirectToAction(nameof(Index));
        }

        // 4. Xóa khuyến mãi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            try
            {
                if (!await promotionService.DeleteAsync(id, cancellationToken))
                {
                    TempData["Error"] = "Không thể xóa khuyến mãi này!";
                }
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
