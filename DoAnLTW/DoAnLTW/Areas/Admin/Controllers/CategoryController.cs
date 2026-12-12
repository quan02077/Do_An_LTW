using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers
{
    public class CategoryController(ICategoryService categoryService) : AdminBaseController
    {
        // 1. Danh sách tổng hợp
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var model = await categoryService.GetAllAsync(cancellationToken);
            return View(model);
        }

        // 2. Thêm Loại túi
        public IActionResult AddLoaiTui() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLoaiTui(TypeViewModel loaiTui, CancellationToken cancellationToken)
        {
            if (ModelState.IsValid && await categoryService.LoaiTuiNameExistsAsync(loaiTui.TenLoai, null, cancellationToken))
            {
                ModelState.AddModelError(nameof(loaiTui.TenLoai), "Tên loại túi này đã tồn tại.");
            }

            if (!ModelState.IsValid) return View(loaiTui);
            if (!await categoryService.AddLoaiTuiAsync(loaiTui, cancellationToken))
            {
                ModelState.AddModelError(nameof(loaiTui.TenLoai), "Tên loại túi này đã tồn tại.");
                return View(loaiTui);
            }
            return RedirectToAction("Index");
        }

        // 3. Thêm Thương hiệu
        public IActionResult AddThuongHieu() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddThuongHieu(BrandViewModel thuongHieu, CancellationToken cancellationToken)
        {
            if (ModelState.IsValid && await categoryService.ThuongHieuNameExistsAsync(thuongHieu.TenThuongHieu, null, cancellationToken))
            {
                ModelState.AddModelError(nameof(thuongHieu.TenThuongHieu), "Tên thương hiệu này đã tồn tại.");
            }

            if (!ModelState.IsValid) return View(thuongHieu);
            if (!await categoryService.AddThuongHieuAsync(thuongHieu, cancellationToken))
            {
                ModelState.AddModelError(nameof(thuongHieu.TenThuongHieu), "Tên thương hiệu này đã tồn tại.");
                return View(thuongHieu);
            }
            return RedirectToAction("Index");
        }

        // 4. Sửa Loại túi
        public async Task<IActionResult> EditLoaiTui(int maLoai, CancellationToken cancellationToken)
        {
            var loaiTui = await categoryService.GetLoaiTuiByIdAsync(maLoai, cancellationToken);
            if (loaiTui == null) return NotFound();
            return View(loaiTui);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLoaiTui(int maLoai, TypeViewModel loaiTui, CancellationToken cancellationToken)
        {
            if (ModelState.IsValid && await categoryService.LoaiTuiNameExistsAsync(loaiTui.TenLoai, maLoai, cancellationToken))
            {
                ModelState.AddModelError(nameof(loaiTui.TenLoai), "Tên loại túi này đã tồn tại.");
            }

            if (!ModelState.IsValid) return View(loaiTui);
            if (!await categoryService.UpdateLoaiTuiAsync(maLoai, loaiTui, cancellationToken))
            {
                ModelState.AddModelError(nameof(loaiTui.TenLoai), "Tên loại túi này đã tồn tại hoặc loại túi không còn.");
                return View(loaiTui);
            }
            return RedirectToAction("Index");
        }

        // 5. Sửa Thương hiệu
        public async Task<IActionResult> EditThuongHieu(int maThuongHieu, CancellationToken cancellationToken)
        {
            var thuongHieu = await categoryService.GetThuongHieuByIdAsync(maThuongHieu, cancellationToken);
            if (thuongHieu == null) return NotFound();
            return View(thuongHieu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditThuongHieu(int maThuongHieu, BrandViewModel thuongHieu, CancellationToken cancellationToken)
        {
            if (ModelState.IsValid && await categoryService.ThuongHieuNameExistsAsync(thuongHieu.TenThuongHieu, maThuongHieu, cancellationToken))
            {
                ModelState.AddModelError(nameof(thuongHieu.TenThuongHieu), "Tên thương hiệu này đã tồn tại.");
            }

            if (!ModelState.IsValid) return View(thuongHieu);
            if (!await categoryService.UpdateThuongHieuAsync(maThuongHieu, thuongHieu, cancellationToken))
            {
                ModelState.AddModelError(nameof(thuongHieu.TenThuongHieu), "Tên thương hiệu này đã tồn tại hoặc thương hiệu không còn.");
                return View(thuongHieu);
            }
            return RedirectToAction("Index");
        }

        // 6. Xóa Loại túi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteLoaiTui(int maLoai, CancellationToken cancellationToken)
        {
            try
            {
                var result = await categoryService.DeleteLoaiTuiAsync(maLoai, cancellationToken);
                if (!result)
                {
                    TempData["Error"] = "Không thể xóa loại túi này vì đang có sản phẩm thuộc về nó!";
                }
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Index");
        }

        // 7. Xóa Thương hiệu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteThuongHieu(int maThuongHieu, CancellationToken cancellationToken)
        {
            try
            {
                var result = await categoryService.DeleteThuongHieuAsync(maThuongHieu, cancellationToken);
                if (!result)
                {
                    TempData["Error"] = "Không thể xóa thương hiệu này vì đang có sản phẩm thuộc về nó!";
                }
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
