using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Services;

public record ManagedAccount(int Id, string Username, string Role, string? CustomerName, bool IsVip);

public interface IRoleManagementService
{
    Task<List<ManagedAccount>> ListAsync(CancellationToken ct = default);
    Task SetStaffAsync(int id, bool staff, CancellationToken ct = default);
    Task SetVipAsync(int id, bool vip, CancellationToken ct = default);
}

public class RoleManagementService(DbContext_TuiXach db) : IRoleManagementService
{
    public async Task<List<ManagedAccount>> ListAsync(CancellationToken ct = default) =>
        await db.TaiKhoans.AsNoTracking().OrderBy(x => x.tenDangNhap)
            .Select(x => new ManagedAccount(x.maTK, x.tenDangNhap, x.vaiTro,
                x.KhachHang == null ? null : x.KhachHang.hoTen,
                x.KhachHang != null && x.KhachHang.isVip))
            .ToListAsync(ct);

    public async Task SetStaffAsync(int id, bool staff, CancellationToken ct = default)
    {
        var account = await db.TaiKhoans.Include(x => x.KhachHang)
            .SingleOrDefaultAsync(x => x.maTK == id, ct)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");
        if (account.vaiTro == Roles.Admin)
            throw new InvalidOperationException("Không thể sửa quyền quản trị viên.");
        if (staff && account.vaiTro != Roles.Customer || !staff && account.vaiTro != Roles.Staff)
            throw new InvalidOperationException("Tài khoản không ở trạng thái có thể đổi quyền.");

        account.vaiTro = staff ? Roles.Staff : Roles.Customer;
        if (staff && account.KhachHang != null) account.KhachHang.isVip = false;
        if (!staff && account.KhachHang == null)
        {
            account.KhachHang = new KhachHang
            {
                hoTen = account.tenDangNhap,
                GioHang = new GioHang { ngayTao = DateTime.Now }
            };
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task SetVipAsync(int id, bool vip, CancellationToken ct = default)
    {
        var account = await db.TaiKhoans.Include(x => x.KhachHang)
            .SingleOrDefaultAsync(x => x.maTK == id, ct)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");
        if (account.vaiTro != Roles.Customer || account.KhachHang == null)
            throw new InvalidOperationException("Chỉ có thể cấp VIP cho tài khoản khách hàng.");

        account.KhachHang.isVip = vip;
        await db.SaveChangesAsync(ct);
    }
}
