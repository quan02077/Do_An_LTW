using DoAnLTW.Filters;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

/// <summary>Sổ địa chỉ giao hàng: mọi thao tác lọc theo khách đang đăng nhập, địa chỉ của người khác trả 404.</summary>
[Authorize, KhachHangOnly]
public class AddressesController(IAddressBookService book, ICurrentCustomerService customer) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewBag.Items = await book.ListAsync(await customer.GetRequiredCustomerIdAsync(ct), ct);
        return View(new AddressInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddressInput input, CancellationToken ct)
    {
        var maKh = await customer.GetRequiredCustomerIdAsync(ct);
        if (ModelState.IsValid)
        {
            var result = await book.AddAsync(maKh, input, ct);
            if (result.Success) { TempData["AddressOk"] = "Đã lưu địa chỉ."; return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError(string.Empty, result.Error ?? "Không thể lưu địa chỉ.");
        }
        ViewBag.Items = await book.ListAsync(maKh, ct);
        return View(nameof(Index), input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, AddressInput input, CancellationToken ct)
    {
        var maKh = await customer.GetRequiredCustomerIdAsync(ct);
        if (!ModelState.IsValid) { TempData["AddressError"] = "Thông tin địa chỉ chưa hợp lệ."; return RedirectToAction(nameof(Index)); }
        var result = await book.UpdateAsync(maKh, id, input, ct);
        if (!result.Success && result.Error == "Không tìm thấy địa chỉ.") return NotFound();
        TempData[result.Success ? "AddressOk" : "AddressError"] = result.Success ? "Đã cập nhật địa chỉ." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefault(int id, CancellationToken ct) =>
        await book.SetDefaultAsync(await customer.GetRequiredCustomerIdAsync(ct), id, ct) ? RedirectToAction(nameof(Index)) : NotFound();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await book.DeleteAsync(await customer.GetRequiredCustomerIdAsync(ct), id, ct) ? RedirectToAction(nameof(Index)) : NotFound();
}
