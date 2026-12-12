using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public interface IAccountService
{
    Task<TaiKhoan?> ValidateCredentialsAsync(string tenDangNhap, string matKhau, CancellationToken cancellationToken = default);
    Task<ServiceResult<TaiKhoan>> RegisterAsync(RegisterViewModel request, CancellationToken cancellationToken = default);
    Task<ProfileViewModel?> GetProfileAsync(int maTk, CancellationToken cancellationToken = default);
    Task<ServiceResult> UpdateProfileAsync(int maTk, ProfileViewModel request, CancellationToken cancellationToken = default);
    Task<ServiceResult> ChangePasswordAsync(int maTk, string matKhauHienTai, string matKhauMoi, CancellationToken cancellationToken = default);
    Task<ServiceResult> SendResetPasswordEmailAsync(string email, string linkTemplate, CancellationToken cancellationToken = default);
    Task<ServiceResult> ResetPasswordWithTokenAsync(string token, string matKhauMoi, CancellationToken cancellationToken = default);
}

public class AccountService(DbContext_TuiXach db, IPasswordService passwordService, IEmailService emailService, IMemoryCache cache) : IAccountService
{
    private static readonly object ResetTokenLock = new();

    public async Task<TaiKhoan?> ValidateCredentialsAsync(string tenDangNhap, string matKhau, CancellationToken ct = default)
    {
        var account = await db.TaiKhoans.SingleOrDefaultAsync(x => x.tenDangNhap == tenDangNhap, ct);
        return account is not null && passwordService.Verify(account, matKhau) ? account : null;
    }

    public async Task<ServiceResult<TaiKhoan>> RegisterAsync(RegisterViewModel request, CancellationToken ct = default)
    {
        var tenDangNhap = request.TenDangNhap.Trim();
        var email = request.Email.Trim();

        if (await db.TaiKhoans.AnyAsync(x => x.tenDangNhap.ToLower() == tenDangNhap.ToLower(), ct))
        {
            return ServiceResult<TaiKhoan>.Fail("Tên đăng nhập này đã được sử dụng. Vui lòng chọn tên khác.", nameof(request.TenDangNhap));
        }

        if (await db.KhachHangs.AnyAsync(x => x.email != null && x.email.ToLower() == email.ToLower(), ct))
        {
            return ServiceResult<TaiKhoan>.Fail("Địa chỉ email này đã được đăng ký. Vui lòng chọn email khác hoặc đăng nhập.", nameof(request.Email));
        }

        // 3 bảng phải cùng thành công hoặc cùng thất bại -> transaction.
        // nếu có exception, await using sẽ dispose transaction và tự rollback.
        try
        {
            return await CreateAccountAsync(request, tenDangNhap, email, ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            // hai yêu cầu đăng ký song song cùng tên/email: chỉ số duy nhất ở CSDL chặn bản thứ hai (giao dịch đã rollback).
            db.ChangeTracker.Clear();
            return await db.TaiKhoans.AnyAsync(x => x.tenDangNhap == tenDangNhap, ct)
                ? ServiceResult<TaiKhoan>.Fail("Tên đăng nhập này đã được sử dụng. Vui lòng chọn tên khác.", nameof(request.TenDangNhap))
                : ServiceResult<TaiKhoan>.Fail("Địa chỉ email này đã được đăng ký. Vui lòng chọn email khác hoặc đăng nhập.", nameof(request.Email));
        }
    }

    private async Task<ServiceResult<TaiKhoan>> CreateAccountAsync(RegisterViewModel request, string tenDangNhap, string email, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // vai trò luôn là khách hàng: tài khoản người bán chỉ được tạo bởi quản trị (seed/CSDL),
        // không bao giờ lấy vai trò từ dữ liệu form.
        var account = new TaiKhoan { tenDangNhap = tenDangNhap, vaiTro = Roles.Customer };
        account.matKhau = passwordService.Hash(account, request.MatKhau);
        db.TaiKhoans.Add(account);
        await db.SaveChangesAsync(ct);

        var customer = new KhachHang
        {
            maTK = account.maTK,
            hoTen = request.HoTen.Trim(),
            email = email,
            sdt = request.SoDienThoai.Trim(),
            diaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim()
        };
        db.KhachHangs.Add(customer);
        await db.SaveChangesAsync(ct);

        db.GioHangs.Add(new GioHang { maKH = customer.maKH });
        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return ServiceResult<TaiKhoan>.Ok(account);
    }

    public async Task<ProfileViewModel?> GetProfileAsync(int maTk, CancellationToken ct = default)
    {
        var account = await db.TaiKhoans
            .Include(x => x.KhachHang)
                .ThenInclude(kh => kh!.DonHangs)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.maTK == maTk, ct);

        if (account is null) return null;

        var customer = account.KhachHang;
        var tongChiTieu = customer?.DonHangs.Where(d => d.trangThai != OrderStatus.DaHuy).Sum(d => d.tongTien) ?? 0;

        return new ProfileViewModel
        {
            MaKH = customer?.maKH ?? 0,
            TenDangNhap = account.tenDangNhap,
            VaiTro = account.vaiTro,
            HoTen = customer?.hoTen ?? string.Empty,
            Email = customer?.email ?? string.Empty,
            SoDienThoai = customer?.sdt ?? string.Empty,
            DiaChi = customer?.diaChi,
            SoDonHang = customer?.DonHangs.Count ?? 0,
            TongChiTieu = customer?.DonHangs.Where(d => d.trangThai != OrderStatus.DaHuy).Sum(d => d.tongTien) ?? 0,
            IsVip = customer?.isVip ?? false,
            NgaySinh = customer?.ngaySinh
        };
    }

    public async Task<ServiceResult> UpdateProfileAsync(int maTk, ProfileViewModel request, CancellationToken ct = default)
    {
        var account = await db.TaiKhoans.Include(x => x.KhachHang).FirstOrDefaultAsync(x => x.maTK == maTk, ct);
        if (account is null) return ServiceResult.Fail("Không tìm thấy tài khoản.");

        var email = request.Email.Trim();
        var emailExists = await db.KhachHangs.AnyAsync(
            x => x.maTK != maTk && x.email != null && x.email.ToLower() == email.ToLower(), ct);
        if (emailExists)
        {
            return ServiceResult.Fail("Địa chỉ email này đã được sử dụng bởi một tài khoản khác.", nameof(request.Email));
        }

        // tạo hồ sơ lần đầu khi người dùng tự gửi form.
        var customer = account.KhachHang;
        if (request.NgaySinh.HasValue)
        {
            var birthday = request.NgaySinh.Value.Date;
            if (birthday < new DateTime(1900, 1, 1) || birthday > VietnamTime.Now.Date)
                return ServiceResult.Fail("Ngày sinh không hợp lệ.", nameof(request.NgaySinh));
            if (customer?.ngaySinh != null && customer.ngaySinh.Value.Date != birthday)
                return ServiceResult.Fail("Ngày sinh đã xác nhận không thể tự thay đổi.", nameof(request.NgaySinh));
        }
        else if (customer?.ngaySinh != null)
        {
            return ServiceResult.Fail("Ngày sinh đã xác nhận không thể xóa.", nameof(request.NgaySinh));
        }
        if (customer is null)
        {
            customer = new KhachHang { maTK = account.maTK };
            db.KhachHangs.Add(customer);
        }

        customer.hoTen = request.HoTen.Trim();
        customer.email = email;
        customer.sdt = request.SoDienThoai.Trim();
        customer.diaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim();
        customer.ngaySinh ??= request.NgaySinh?.Date;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Fail("Địa chỉ email này đã được sử dụng bởi một tài khoản khác.", nameof(request.Email));
        }
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ChangePasswordAsync(int maTk, string matKhauHienTai, string matKhauMoi, CancellationToken ct = default)
    {
        var account = await db.TaiKhoans.FirstOrDefaultAsync(x => x.maTK == maTk, ct);
        if (account is null) return ServiceResult.Fail("Không tìm thấy tài khoản.");

        if (!passwordService.Verify(account, matKhauHienTai))
        {
            return ServiceResult.Fail("Mật khẩu hiện tại không chính xác.");
        }

        account.matKhau = passwordService.Hash(account, matKhauMoi);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SendResetPasswordEmailAsync(string email, string linkTemplate, CancellationToken ct = default)
    {
        var cleanEmail = email.Trim().ToLower();
        var customer = await db.KhachHangs
            .FirstOrDefaultAsync(k => k.email != null && k.email.ToLower() == cleanEmail, ct);

        // Bảo mật: Dù có email hay không thì vẫn trả về OK để chống kẻ xấu dò email
        if (customer == null) return ServiceResult.Ok();

        // Tạo token ngẫu nhiên (32 ký tự hex) & lưu vào cache trong 15 phút
        var token = Guid.NewGuid().ToString("N");
        cache.Set($"{DoAnLTW.Constants.AppConstants.CacheKeys.PasswordResetPrefix}{token}", customer.maTK, TimeSpan.FromMinutes(15));

        // Ghép link và gửi email
        var resetLink = string.Format(linkTemplate, token);
        try
        {
            await emailService.SendPasswordResetAsync(customer.email!, customer.hoTen, resetLink, ct);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Email Error] Không gửi được mail reset password: {ex.Message}");
        }

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ResetPasswordWithTokenAsync(string token, string matKhauMoi, CancellationToken ct = default)
    {
        // nhận token một cách nguyên tử: kiểm tra và xóa trong cùng một khóa, nên hai yêu cầu song song cùng token
        // chỉ có đúng một yêu cầu lấy được (token chỉ dùng một lần).
        int maTk;
        var tokenKey = $"{DoAnLTW.Constants.AppConstants.CacheKeys.PasswordResetPrefix}{token}";
        lock (ResetTokenLock)
        {
            if (string.IsNullOrWhiteSpace(token) || !cache.TryGetValue(tokenKey, out maTk))
            {
                return ServiceResult.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn (chỉ có hiệu lực trong 15 phút). Vui lòng yêu cầu lại.");
            }
            cache.Remove(tokenKey);
        }

        var account = await db.TaiKhoans.FindAsync([maTk], ct);
        if (account == null)
        {
            return ServiceResult.Fail("Tài khoản không tồn tại trong hệ thống.");
        }

        // Băm mật khẩu mới và lưu vào CSDL
        account.matKhau = passwordService.Hash(account, matKhauMoi);
        await db.SaveChangesAsync(ct);

        return ServiceResult.Ok();
    }
}
