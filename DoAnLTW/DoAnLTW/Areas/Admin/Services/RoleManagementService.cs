using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Services;

public record ManagedAccount(int Id, string Username, string Role, string? CustomerName, bool IsVip, decimal CompletedSpending = 0m)
{
    public bool IsVipEligible => CompletedSpending >= RoleManagementService.VipSpendingThreshold;
}

public interface IRoleManagementService
{
    Task<List<ManagedAccount>> ListAsync(CancellationToken ct = default);
    Task SetStaffAsync(int id, bool staff, CancellationToken ct = default);
    Task SetVipAsync(int id, bool vip, CancellationToken ct = default);
}

public class RoleManagementService(DbContext_TuiXach db, AccountConnectionTracker connections) : IRoleManagementService
{
    public RoleManagementService(DbContext_TuiXach db) : this(db, new AccountConnectionTracker()) { }
    public const decimal VipSpendingThreshold = 5_000_000m;

    public async Task<List<ManagedAccount>> ListAsync(CancellationToken ct = default) =>
        await db.TaiKhoans.AsNoTracking().OrderBy(x => x.tenDangNhap)
            .Select(x => new ManagedAccount(
                x.maTK,
                x.tenDangNhap,
                x.vaiTro,
                x.KhachHang == null ? null : x.KhachHang.hoTen,
                x.KhachHang != null && x.KhachHang.isVip,
                x.KhachHang == null
                    ? 0m
                    : x.KhachHang.DonHangs
                        .Where(d => d.trangThai == OrderStatus.HoanTat)
                        .Sum(d => (decimal?)d.tongTien) ?? 0m))
            .ToListAsync(ct);

    // hai Admin đổi quyền cùng một tài khoản: khóa theo tài khoản + giao dịch Serializable, người đến sau đọc lại trạng thái mới
    // (thường nhận thông báo "không ở trạng thái có thể đổi quyền" thay vì ghi đè hoặc lỗi 500).
    private Task RunAsync(int id, Func<Task> work, CancellationToken ct) =>
        ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockAccountAsync(db, id, ct);
            await work();
        }, "Tài khoản đang được cập nhật bởi người khác, vui lòng tải lại trang rồi thử lại.", ct: ct);

    public async Task SetStaffAsync(int id, bool staff, CancellationToken ct = default)
    {
        await RunAsync(id, () => SetStaffCoreAsync(id, staff, ct), ct);
        connections.AbortAccount(id);
    }

    public Task SetVipAsync(int id, bool vip, CancellationToken ct = default) =>
        RunAsync(id, () => SetVipCoreAsync(id, vip, ct), ct);

    private async Task SetStaffCoreAsync(int id, bool staff, CancellationToken ct)
    {
        var account = await db.TaiKhoans.Include(x => x.KhachHang)
            .SingleOrDefaultAsync(x => x.maTK == id, ct)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");
        if (account.vaiTro == Roles.Admin)
            throw new InvalidOperationException("Không thể sửa quyền quản trị viên.");
        if (staff && account.vaiTro != Roles.Customer || !staff && account.vaiTro != Roles.Staff)
            throw new InvalidOperationException("Tài khoản không ở trạng thái có thể đổi quyền.");

        account.vaiTro = staff ? Roles.Staff : Roles.Customer;
        account.PhienQuyen++;
        if (staff && account.KhachHang != null) account.KhachHang.isVip = false;
        if (!staff && account.KhachHang == null)
        {
            account.KhachHang = new KhachHang
            {
                hoTen = account.tenDangNhap,
                GioHang = new GioHang()
            };
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task SetVipCoreAsync(int id, bool vip, CancellationToken ct)
    {
        var account = await db.TaiKhoans.Include(x => x.KhachHang)
            .SingleOrDefaultAsync(x => x.maTK == id, ct)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");
        if (account.vaiTro != Roles.Customer || account.KhachHang == null)
            throw new InvalidOperationException("Chỉ có thể cấp VIP cho tài khoản khách hàng.");

        if (vip)
        {
            var completedSpending = await db.DonHangs
                .Where(d => d.maKH == account.KhachHang.maKH && d.trangThai == OrderStatus.HoanTat)
                .SumAsync(d => (decimal?)d.tongTien, ct) ?? 0m;
            if (completedSpending < VipSpendingThreshold)
            {
                throw new InvalidOperationException(
                    $"Khách hàng cần tổng chi tiêu đơn hoàn tất từ {VipSpendingThreshold:N0} đ trở lên mới được cấp VIP (hiện tại: {completedSpending:N0} đ).");
            }
        }

        account.KhachHang.isVip = vip;
        await db.SaveChangesAsync(ct);
    }
}
