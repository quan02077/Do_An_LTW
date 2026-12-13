using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using System.Text;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Controllers;

public sealed class InventoryController(DbContext_TuiXach db) : AdminBaseController
{
    public sealed class ReceiptInput
    {
        [Required, StringLength(64)] public string RequestKey { get; set; } = string.Empty;
        [StringLength(300)] public string? Note { get; set; }
        [Required, MinLength(1)] public List<ReceiptLineInput> Lines { get; set; } = [];
    }

    public sealed class ReceiptLineInput
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public async Task<IActionResult> Index(int? productId, string? type, DateTime? from, DateTime? to, int page = 1)
    {
        page = Math.Clamp(page, 1, 100000);
        var query = db.LichSuTonKhos.AsNoTracking().Include(x => x.TuiXach).AsQueryable();
        if (productId.HasValue) query = query.Where(x => x.MaTui == productId.Value);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.Loai == type);
        if (from.HasValue) query = query.Where(x => x.TaoLuc >= from.Value);
        if (to.HasValue) query = query.Where(x => x.TaoLuc < to.Value.Date.AddDays(1));
        ViewBag.Total = await query.CountAsync();
        ViewBag.Page = page;
        return View(await query.OrderByDescending(x => x.TaoLuc).ThenByDescending(x => x.Id)
            .Skip((page - 1) * 30).Take(30).ToListAsync());
    }

    public async Task<IActionResult> Export(int? productId, string? type, DateTime? from, DateTime? to)
    {
        var query = db.LichSuTonKhos.AsNoTracking().Include(x => x.TuiXach).AsQueryable();
        if (productId.HasValue) query = query.Where(x => x.MaTui == productId.Value);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.Loai == type);
        if (from.HasValue) query = query.Where(x => x.TaoLuc >= from.Value);
        if (to.HasValue) query = query.Where(x => x.TaoLuc < to.Value.Date.AddDays(1));
        var rows = await query.OrderByDescending(x => x.Id).Take(10000).ToListAsync();
        static string Cell(string? value)
        {
            value ??= "";
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var csv = new StringBuilder("\uFEFFMã túi,Sản phẩm,Loại,Thay đổi,Tồn sau,Tham chiếu,Lúc\r\n");
        foreach (var row in rows)
            csv.AppendJoin(',', Cell(row.MaTui.ToString()), Cell(row.TuiXach.tenTui), Cell(row.Loai),
                Cell(row.SoLuongThayDoi.ToString()), Cell(row.TonSau.ToString()), Cell(row.ThamChieu), Cell(row.TaoLuc.ToString("O"))).Append("\r\n");
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", "lich-su-ton-kho.csv");
    }

    public async Task<IActionResult> Receive()
    {
        ViewBag.Products = await db.TuiXachs.AsNoTracking().OrderBy(x => x.tenTui)
            .Select(x => new SelectListItem { Value = x.maTui.ToString(), Text = x.tenTui }).ToListAsync();
        return View(new ReceiptInput { RequestKey = Guid.NewGuid().ToString("N"), Lines = [new ReceiptLineInput()] });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(ReceiptInput input, CancellationToken cancellationToken)
    {
        input.Lines = input.Lines.Where(x => x.ProductId > 0 || x.Quantity > 0).ToList();
        if (input.Lines.Count == 0 || input.Lines.Any(x => x.ProductId <= 0 || x.Quantity is < 1 or > 100000))
            ModelState.AddModelError(nameof(input.Lines), "Chọn ít nhất một sản phẩm và số lượng từ 1 đến 100.000.");
        if (input.Lines.GroupBy(x => x.ProductId).Any(x => x.Count() > 1)) ModelState.AddModelError(nameof(input.Lines), "Mỗi sản phẩm chỉ xuất hiện một lần trong phiếu.");
        if (!ModelState.IsValid) return BadRequest(ModelState);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await ConcurrencyGuard.AppLockAsync(db, "basau:receipt:" + input.RequestKey, cancellationToken);
        if (await db.PhieuNhapKhos.AnyAsync(x => x.MaYeuCau == input.RequestKey, cancellationToken))
            return RedirectToAction(nameof(Index));
        var ids = input.Lines.Select(x => x.ProductId).OrderBy(x => x).ToArray();
        await ConcurrencyGuard.LockProductsAsync(db, ids, cancellationToken);
        var products = await db.TuiXachs.Where(x => ids.Contains(x.maTui)).OrderBy(x => x.maTui).ToDictionaryAsync(x => x.maTui, cancellationToken);
        if (products.Count != ids.Length) return BadRequest("Sản phẩm không tồn tại.");
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var receipt = new PhieuNhapKho { MaYeuCau = input.RequestKey, GhiChu = input.Note,
            NguoiThucHienId = int.TryParse(actor, out var actorId) ? actorId : null };
        foreach (var line in input.Lines)
        {
            var product = products[line.ProductId];
            product.soLuong = checked(product.soLuong + line.Quantity);
            receipt.DongPhieu.Add(new DongPhieuNhapKho { TuiXach = product, SoLuong = line.Quantity });
        }
        db.PhieuNhapKhos.Add(receipt);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }
}
