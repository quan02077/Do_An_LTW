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
    public const int MaxReceiptLines = 100;

    public sealed class ReceiptInput
    {
        [Required(ErrorMessage = "Phiếu nhập không hợp lệ, vui lòng tải lại trang và thử lại.")]
        [StringLength(64, ErrorMessage = "Mã phiếu nhập không quá 64 ký tự.")]
        public string RequestKey { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Ghi chú không quá 300 ký tự.")]
        public string? Note { get; set; }

        [Required(ErrorMessage = "Chọn ít nhất một sản phẩm và số lượng từ 1 đến 100.000.")]
        [MinLength(1, ErrorMessage = "Chọn ít nhất một sản phẩm và số lượng từ 1 đến 100.000.")]
        [MaxLength(MaxReceiptLines, ErrorMessage = "Mỗi phiếu nhập tối đa 100 dòng sản phẩm.")]
        public List<ReceiptLineInput> Lines { get; set; } = [];
    }

    public sealed class ReceiptLineInput
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    private static readonly DateTime MinFilterDate = new(2000, 1, 1);
    private static readonly DateTime MaxFilterDate = new(2100, 12, 31);

    internal static string FormatReference(LichSuTonKho row)
    {
        if (row.MaDH.HasValue) return $"DH{row.MaDH.Value:D2}";
        var reference = row.ThamChieu?.Trim();
        if (string.IsNullOrEmpty(reference)) return string.Empty;
        if (reference.StartsWith("Migration ", StringComparison.OrdinalIgnoreCase))
            return "Tồn đầu kỳ (khởi tạo sổ kho)";
        return reference.StartsWith("Phiếu ", StringComparison.OrdinalIgnoreCase)
            ? reference[6..]
            : reference;
    }

    // TaoLuc lưu UTC; ngày lọc do Admin nhập theo giờ Việt Nam (UTC+7, không có giờ mùa hè) nên quy đổi trước khi so sánh.
    internal static IQueryable<LichSuTonKho> ApplyDateRange(IQueryable<LichSuTonKho> query, DateTime? from, DateTime? to)
    {
        var offset = TimeSpan.FromHours(7);
        // ngày do Admin nhập có thể là 0001-01-01 hoặc 9999-12-31: kẹp vào khoảng hợp lý để phép cộng/trừ không tràn DateTime (từng gây lỗi 500).
        static DateTime Bound(DateTime d) => d.Date < MinFilterDate ? MinFilterDate : d.Date > MaxFilterDate ? MaxFilterDate : d.Date;
        // khoảng nằm hoàn toàn ngoài [2000, 2100] không có dữ liệu: trả tập rỗng thay vì kẹp thành ngày biên (làm lọc sai).
        if ((to.HasValue && to.Value.Date < MinFilterDate) || (from.HasValue && from.Value.Date > MaxFilterDate))
            return query.Where(_ => false);
        if (from.HasValue) { var utc = Bound(from.Value) - offset; query = query.Where(x => x.TaoLuc >= utc); }
        if (to.HasValue) { var utc = Bound(to.Value).AddDays(1) - offset; query = query.Where(x => x.TaoLuc < utc); }
        return query;
    }

    public async Task<IActionResult> Index(int? productId, string? type, DateTime? from, DateTime? to, int page = 1)
    {
        page = Math.Clamp(page, 1, 100000);
        var query = db.LichSuTonKhos.AsNoTracking().Include(x => x.TuiXach).AsQueryable();
        if (productId.HasValue) query = query.Where(x => x.MaTui == productId.Value);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.Loai == type);
        query = ApplyDateRange(query, from, to);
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
        query = ApplyDateRange(query, from, to);
        var rows = await query.OrderByDescending(x => x.Id).Take(10000).ToListAsync();
        var csv = new StringBuilder("\uFEFFMã túi,Sản phẩm,Loại,Thay đổi,Tồn sau,Tham chiếu,Lúc\r\n");
        foreach (var row in rows)
            csv.AppendJoin(',', CsvCell.Escape(row.MaTui.ToString()), CsvCell.Escape(row.TuiXach.tenTui), CsvCell.Escape(row.Loai),
                CsvCell.Escape(row.SoLuongThayDoi.ToString()), CsvCell.Escape(row.TonSau.ToString()), CsvCell.Escape(FormatReference(row)),
                CsvCell.Escape(VietnamTime.FromUtc(row.TaoLuc).ToString("dd/MM/yyyy HH:mm"))).Append("\r\n");
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", "lich-su-ton-kho.csv");
    }

    public async Task<IActionResult> Receive()
    {
        ViewBag.Products = await db.TuiXachs.AsNoTracking().OrderBy(x => x.tenTui)
            .Select(x => new SelectListItem { Value = x.maTui.ToString(), Text = x.tenTui }).ToListAsync();
        return View(new ReceiptInput { RequestKey = Guid.NewGuid().ToString("N"), Lines = [new ReceiptLineInput()] });
    }

    private async Task<IActionResult> ReceiveFormAsync(ReceiptInput input, string? error, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(error)) ModelState.AddModelError(string.Empty, error);
        ViewBag.Products = await db.TuiXachs.AsNoTracking().OrderBy(x => x.tenTui)
            .Select(x => new SelectListItem { Value = x.maTui.ToString(), Text = x.tenTui }).ToListAsync(ct);
        input.Lines ??= [];
        if (input.Lines.Count == 0) input.Lines.Add(new ReceiptLineInput());
        return View("Receive", input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(ReceiptInput input, CancellationToken cancellationToken)
    {
        input ??= new ReceiptInput();
        input.Lines ??= [];

        if (!ModelState.IsValid)
            return await ReceiveFormAsync(input, null, cancellationToken);
        if (input.Lines.Count > MaxReceiptLines)
            return await ReceiveFormAsync(input, "Mỗi phiếu nhập tối đa 100 dòng sản phẩm.", cancellationToken);

        var activeLines = input.Lines.Where(x => x is not null && (x.ProductId != 0 || x.Quantity != 0)).ToList();
        if (string.IsNullOrWhiteSpace(input.RequestKey) || input.RequestKey.Length > 64)
            return await ReceiveFormAsync(input, "Phiếu nhập không hợp lệ, vui lòng tải lại trang và thử lại.", cancellationToken);
        if (activeLines.Count == 0 || activeLines.Any(x => x.ProductId <= 0 || x.Quantity is < 1 or > 100000))
            return await ReceiveFormAsync(input, "Chọn ít nhất một sản phẩm và số lượng từ 1 đến 100.000.", cancellationToken);
        if (activeLines.GroupBy(x => x.ProductId).Any(x => x.Count() > 1))
            return await ReceiveFormAsync(input, "Mỗi sản phẩm chỉ xuất hiện một lần trong phiếu.", cancellationToken);
        if (input.Note is { Length: > 300 })
            return await ReceiveFormAsync(input, "Ghi chú không quá 300 ký tự.", cancellationToken);

        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        string? error;
        try
        {
            error = await ConcurrencyGuard.RunSerializableAsync<string?>(db, async () =>
            {
                await ConcurrencyGuard.AppLockAsync(db, "basau:receipt:" + input.RequestKey, cancellationToken);
                if (await db.PhieuNhapKhos.AnyAsync(x => x.MaYeuCau == input.RequestKey, cancellationToken))
                    return null;
                var ids = activeLines.Select(x => x.ProductId).OrderBy(x => x).ToArray();
                await ConcurrencyGuard.LockProductsAsync(db, ids, cancellationToken);
                var products = await db.TuiXachs.Where(x => ids.Contains(x.maTui)).OrderBy(x => x.maTui).ToDictionaryAsync(x => x.maTui, cancellationToken);
                if (products.Count != ids.Length) return "Có sản phẩm trong phiếu không còn tồn tại.";
                var receipt = new PhieuNhapKho { MaYeuCau = input.RequestKey, GhiChu = input.Note,
                    NguoiThucHienId = int.TryParse(actor, out var actorId) ? actorId : null };
                foreach (var line in activeLines)
                {
                    var product = products[line.ProductId];
                    if ((long)product.soLuong + line.Quantity > int.MaxValue) return "Số lượng tồn vượt giới hạn cho phép.";
                    product.soLuong += line.Quantity;
                    receipt.DongPhieu.Add(new DongPhieuNhapKho { TuiXach = product, SoLuong = line.Quantity });
                }
                db.PhieuNhapKhos.Add(receipt);
                await db.SaveChangesAsync(cancellationToken);
                return null;
            }, "Hệ thống đang bận, vui lòng thử lại sau ít giây.", null, cancellationToken);
        }
        catch (InvalidOperationException ex) when (ex.InnerException is not null)
        {
            error = ex.Message;
        }
        if (error is not null) return await ReceiveFormAsync(input, error, cancellationToken);
        return RedirectToAction(nameof(Index));
    }
}
