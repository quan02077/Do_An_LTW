using System.Security.Cryptography;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface IExternalLoginService
{
    Task<ServiceResult<TaiKhoan>> ResolveAsync(string? email, bool emailVerified, string? name, CancellationToken ct = default);
}

public sealed class ExternalLoginService(DbContext_TuiXach db, IPasswordService passwords) : IExternalLoginService
{
    public const string Unverified = "Email này đã đăng ký nhưng chưa xác minh. Vui lòng đăng nhập bằng mật khẩu và xác minh email.";
    public const string InvalidEmail = "Google chưa xác minh địa chỉ email. Vui lòng dùng email Google đã xác minh.";

    public async Task<ServiceResult<TaiKhoan>> ResolveAsync(string? email, bool emailVerified, string? name, CancellationToken ct = default)
    {
        var clean = email?.Trim();
        if (!emailVerified || string.IsNullOrWhiteSpace(clean) || clean.Length > 100)
            return ServiceResult<TaiKhoan>.Fail(InvalidEmail);

        try
        {
            return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                // Cùng email đi qua một khóa; truy vấn vẫn chạy trong Serializable để bảo vệ với đăng ký thường.
                await ConcurrencyGuard.AppLockAsync(db, "basau:google:" + Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(clean.ToLowerInvariant()))), ct);
                var existing = await db.KhachHangs.Include(x => x.TaiKhoan)
                    .FirstOrDefaultAsync(x => x.email != null && x.email.Trim().ToLower() == clean.ToLower(), ct);
                if (existing is not null)
                    return existing.TaiKhoan?.EmailDaXacMinh == true
                        ? ServiceResult<TaiKhoan>.Ok(existing.TaiKhoan)
                        : ServiceResult<TaiKhoan>.Fail(Unverified);

                TaiKhoan account;
                do
                {
                    var username = "gg_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
                    if (await db.TaiKhoans.AnyAsync(x => x.tenDangNhap == username, ct)) continue;
                    account = new TaiKhoan { tenDangNhap = username, vaiTro = Roles.Customer, EmailDaXacMinh = true };
                    break;
                } while (true);
                account.matKhau = passwords.Hash(account, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
                db.TaiKhoans.Add(account);
                await db.SaveChangesAsync(ct);
                var displayName = string.IsNullOrWhiteSpace(name) ? clean.Split('@')[0] : name.Trim();
                db.KhachHangs.Add(new KhachHang { maTK = account.maTK, hoTen = displayName[..Math.Min(displayName.Length, 100)], email = clean });
                await db.SaveChangesAsync(ct);
                return ServiceResult<TaiKhoan>.Ok(account);
            }, "Hệ thống đang bận, vui lòng thử lại sau ít giây.", ct: ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            db.ChangeTracker.Clear();
            var existing = await db.KhachHangs.AsNoTracking().Include(x => x.TaiKhoan)
                .FirstOrDefaultAsync(x => x.email != null && x.email.Trim().ToLower() == clean.ToLower(), ct);
            return existing?.TaiKhoan?.EmailDaXacMinh == true
                ? ServiceResult<TaiKhoan>.Ok(existing.TaiKhoan)
                : ServiceResult<TaiKhoan>.Fail(existing is null ? "Không thể tạo tài khoản, vui lòng thử lại." : Unverified);
        }
    }
}
