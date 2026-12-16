using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public sealed record PendingBankOrder(int maDH, decimal tongTien, string tenNguoiNhan);

public interface IOrderLookupService
{
    Task<bool> ExistsAsync(int orderId, CancellationToken ct = default);
    Task<bool> ExistsForCustomerAsync(int orderId, int customerId, CancellationToken ct = default);
    Task<DonHang?> GetCustomerOrderWithItemsAsync(int orderId, int customerId, CancellationToken ct = default);
    Task<IReadOnlyList<PendingBankOrder>> GetPendingBankTransferOrdersAsync(int take, CancellationToken ct = default);
}

/// <summary>Truy vấn đọc đơn hàng đơn giản cho controller (quét QR, mã QR bảo hành, tra bảo hành, màn dev chuyển khoản).</summary>
public sealed class OrderLookupService(DbContext_TuiXach db) : IOrderLookupService
{
    public Task<bool> ExistsAsync(int orderId, CancellationToken ct = default) =>
        db.DonHangs.AnyAsync(x => x.maDH == orderId, ct);

    public Task<bool> ExistsForCustomerAsync(int orderId, int customerId, CancellationToken ct = default) =>
        db.DonHangs.AnyAsync(x => x.maDH == orderId && x.maKH == customerId, ct);

    public Task<DonHang?> GetCustomerOrderWithItemsAsync(int orderId, int customerId, CancellationToken ct = default) =>
        db.DonHangs.AsNoTracking().Where(x => x.maDH == orderId && x.maKH == customerId)
            .Include(x => x.ChiTietDonHangs).ThenInclude(x => x.TuiXach).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<PendingBankOrder>> GetPendingBankTransferOrdersAsync(int take, CancellationToken ct = default) =>
        await db.DonHangs.AsNoTracking()
            .Where(d => d.phuongThucThanhToan == PaymentMethod.ChuyenKhoan &&
                        d.trangThai == OrderStatus.ChoDuyet &&
                        d.trangThaiThanhToan != PaymentStatus.DaThanhToan)
            .OrderByDescending(d => d.maDH)
            .Take(take)
            .Select(d => new PendingBankOrder(d.maDH, d.tongTien, d.tenNguoiNhan))
            .ToListAsync(ct);
}
