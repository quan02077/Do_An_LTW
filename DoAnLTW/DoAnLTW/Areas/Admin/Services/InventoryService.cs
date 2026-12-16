using System.Text;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Services;

public interface IInventoryService
{
    Task<(List<LichSuTonKho> Rows, int Total, int Page)> GetHistoryAsync(
        int? productId, string? type, DateTime? from, DateTime? to, int page, CancellationToken ct = default);
    Task<byte[]> ExportCsvAsync(int? productId, string? type, DateTime? from, DateTime? to, CancellationToken ct = default);
    Task<List<SelectListItem>> GetProductOptionsAsync(CancellationToken ct = default);
    Task<ServiceResult> ReceiveAsync(ReceiptInput input, int? actorId, CancellationToken cancellationToken = default);
}

public sealed class InventoryService(DbContext_TuiXach db) : IInventoryService
{
    private static readonly DateTime MinFilterDate = new(2000, 1, 1);
    private static readonly DateTime MaxFilterDate = new(2100, 12, 31);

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

    private IQueryable<LichSuTonKho> FilterHistory(int? productId, string? type, DateTime? from, DateTime? to)
    {
        var query = db.LichSuTonKhos.AsNoTracking().Include(x => x.TuiXach).AsQueryable();
        if (productId.HasValue) query = query.Where(x => x.MaTui == productId.Value);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(x => x.Loai == type);
        return ApplyDateRange(query, from, to);
    }

    public async Task<(List<LichSuTonKho> Rows, int Total, int Page)> GetHistoryAsync(
        int? productId, string? type, DateTime? from, DateTime? to, int page, CancellationToken ct = default)
    {
        page = Math.Clamp(page, 1, 100000);
        var query = FilterHistory(productId, type, from, to);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.TaoLuc).ThenByDescending(x => x.Id)
            .Skip((page - 1) * 30).Take(30).ToListAsync(ct);
        return (rows, total, page);
    }

    public async Task<byte[]> ExportCsvAsync(
        int? productId, string? type, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = FilterHistory(productId, type, from, to);
        var rows = await query.OrderByDescending(x => x.Id).Take(10000).ToListAsync(ct);
        var csv = new StringBuilder("\uFEFFMã túi,Sản phẩm,Loại,Thay đổi,Tồn sau,Tham chiếu,Lúc\r\n");
        foreach (var row in rows)
            csv.AppendJoin(',', CsvCell.Escape(row.MaTui.ToString()), CsvCell.Escape(row.TuiXach.tenTui), CsvCell.Escape(row.Loai),
                CsvCell.Escape(row.SoLuongThayDoi.ToString()), CsvCell.Escape(row.TonSau.ToString()), CsvCell.Escape(InventoryReference.Format(row)),
                CsvCell.Escape(VietnamTime.FromUtc(row.TaoLuc).ToString("dd/MM/yyyy HH:mm"))).Append("\r\n");
        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    public Task<List<SelectListItem>> GetProductOptionsAsync(CancellationToken ct = default) =>
        db.TuiXachs.AsNoTracking().OrderBy(x => x.tenTui)
            .Select(x => new SelectListItem { Value = x.maTui.ToString(), Text = x.tenTui }).ToListAsync(ct);

    public async Task<ServiceResult> ReceiveAsync(ReceiptInput input, int? actorId, CancellationToken cancellationToken = default)
    {
        input.Lines ??= [];
        if (input.Lines.Count > ReceiptInput.MaxReceiptLines)
            return ServiceResult.Fail("Mỗi phiếu nhập tối đa 100 dòng sản phẩm.");

        var activeLines = input.Lines.Where(x => x is not null && (x.ProductId != 0 || x.Quantity != 0)).ToList();
        if (string.IsNullOrWhiteSpace(input.RequestKey) || input.RequestKey.Length > 64)
            return ServiceResult.Fail("Phiếu nhập không hợp lệ, vui lòng tải lại trang và thử lại.");
        if (activeLines.Count == 0 || activeLines.Any(x => x.ProductId <= 0 || x.Quantity is < 1 or > 100000))
            return ServiceResult.Fail("Chọn ít nhất một sản phẩm và số lượng từ 1 đến 100.000.");
        if (activeLines.GroupBy(x => x.ProductId).Any(x => x.Count() > 1))
            return ServiceResult.Fail("Mỗi sản phẩm chỉ xuất hiện một lần trong phiếu.");
        if (input.Note is { Length: > 300 })
            return ServiceResult.Fail("Ghi chú không quá 300 ký tự.");

        try
        {
            return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                await ConcurrencyGuard.AppLockAsync(db, "basau:receipt:" + input.RequestKey, cancellationToken);
                if (await db.PhieuNhapKhos.AnyAsync(x => x.MaYeuCau == input.RequestKey, cancellationToken))
                    return ServiceResult.Ok();
                var ids = activeLines.Select(x => x.ProductId).OrderBy(x => x).ToArray();
                await ConcurrencyGuard.LockProductsAsync(db, ids, cancellationToken);
                var products = await db.TuiXachs.Where(x => ids.Contains(x.maTui))
                    .OrderBy(x => x.maTui)
                    .ToDictionaryAsync(x => x.maTui, cancellationToken);
                if (products.Count != ids.Length) return ServiceResult.Fail("Có sản phẩm trong phiếu không còn tồn tại.");

                var receipt = new PhieuNhapKho
                {
                    MaYeuCau = input.RequestKey,
                    GhiChu = input.Note,
                    NguoiThucHienId = actorId
                };
                foreach (var line in activeLines)
                {
                    var product = products[line.ProductId];
                    if ((long)product.soLuong + line.Quantity > int.MaxValue) return ServiceResult.Fail("Số lượng tồn vượt giới hạn cho phép.");
                    product.soLuong += line.Quantity;
                    receipt.DongPhieu.Add(new DongPhieuNhapKho { TuiXach = product, SoLuong = line.Quantity });
                }
                db.PhieuNhapKhos.Add(receipt);
                await db.SaveChangesAsync(cancellationToken);
                return ServiceResult.Ok();
            }, "Hệ thống đang bận, vui lòng thử lại sau ít giây.", ct: cancellationToken);
        }
        catch (InvalidOperationException ex) when (ex.InnerException is not null)
        {
            return ServiceResult.Fail(ex.Message);
        }
    }
}
