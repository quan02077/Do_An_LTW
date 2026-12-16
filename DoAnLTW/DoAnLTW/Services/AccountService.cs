using System.Security.Cryptography;
using System.Text;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoAnLTW.Services;

public interface IAccountService
{
    Task<TaiKhoan?> ValidateCredentialsAsync(string tenDangNhap, string matKhau, CancellationToken cancellationToken = default);
    Task<TaiKhoan?> GetAccountAsync(int maTk, CancellationToken cancellationToken = default);
    Task<ServiceResult<TaiKhoan>> RegisterAsync(RegisterViewModel request, CancellationToken cancellationToken = default);
    Task<ProfileViewModel?> GetProfileAsync(int maTk, CancellationToken cancellationToken = default);
    Task<ServiceResult> UpdateProfileAsync(int maTk, ProfileViewModel request, CancellationToken cancellationToken = default);
    Task<ServiceResult> ChangePasswordAsync(int maTk, string matKhauHienTai, string matKhauMoi, CancellationToken cancellationToken = default);
    Task<ServiceResult> SendResetPasswordEmailAsync(string email, string linkTemplate, CancellationToken cancellationToken = default);
    Task<ServiceResult> ResetPasswordWithTokenAsync(string token, string matKhauMoi, CancellationToken cancellationToken = default);
}

public class AccountService(
    DbContext_TuiXach db,
    IPasswordService passwordService,
    IEmailService emailService,
    IMemoryCache? cache = null,
    TimeProvider? timeProvider = null,
    IEmailVerificationService? emailVerification = null) : IAccountService
{
    private static readonly object InMemoryResetTokenLock = new();
    private static readonly TimeSpan ResetTokenTtl = TimeSpan.FromMinutes(15);
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;
    private readonly IMemoryCache? _unusedCache = cache;

    public async Task<TaiKhoan?> ValidateCredentialsAsync(string tenDangNhap, string matKhau, CancellationToken ct = default)
    {
        var cleanUserName = (tenDangNhap ?? string.Empty).Trim();
        if (cleanUserName.Length == 0) return null;
        var account = await db.TaiKhoans.SingleOrDefaultAsync(x => x.tenDangNhap == cleanUserName, ct);
        return account is not null && passwordService.Verify(account, matKhau) ? account : null;
    }

    public Task<TaiKhoan?> GetAccountAsync(int maTk, CancellationToken ct = default) =>
        db.TaiKhoans.AsNoTracking().SingleOrDefaultAsync(x => x.maTK == maTk, ct);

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
        var account = new TaiKhoan { tenDangNhap = tenDangNhap, vaiTro = Roles.Customer, EmailDaXacMinh = emailVerification?.IsRequired != true };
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
        var email = request.Email.Trim();
        var todayVn = _clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).Date;

        try
        {
            return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                await ConcurrencyGuard.LockAccountAsync(db, maTk, ct);
                return await UpdateProfileCoreAsync(maTk, request, email, todayVn, ct);
            }, "Hồ sơ đang được cập nhật đồng thời, vui lòng thử lại.", ct: ct);
        }
        catch (DbUpdateException ex) when (ConcurrencyGuard.IsDuplicateKey(ex))
        {
            db.ChangeTracker.Clear();
            var emailTaken = await db.KhachHangs.AsNoTracking().AnyAsync(
                x => x.maTK != maTk && x.email != null && x.email.ToLower() == email.ToLower(), ct);
            if (emailTaken)
                return ServiceResult.Fail("Địa chỉ email này đã được sử dụng bởi một tài khoản khác.", nameof(request.Email));

            // Trùng khóa maTK khi hai luồng cùng tạo KhachHang lần đầu: đọc lại và cập nhật lần cuối trong khóa tài khoản.
            return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
                await ConcurrencyGuard.LockAccountAsync(db, maTk, ct);
                return await UpdateProfileCoreAsync(maTk, request, email, todayVn, ct);
            }, "Hồ sơ đang được cập nhật đồng thời, vui lòng thử lại.", ct: ct);
        }
        catch (InvalidOperationException ex)
        {
            return ServiceResult.Fail(ex.Message);
        }
    }

    private async Task<ServiceResult> UpdateProfileCoreAsync(
        int maTk, ProfileViewModel request, string email, DateTime todayVn, CancellationToken ct)
    {
        var account = await db.TaiKhoans.Include(x => x.KhachHang).FirstOrDefaultAsync(x => x.maTK == maTk, ct);
        if (account is null) return ServiceResult.Fail("Không tìm thấy tài khoản.");

        var emailExists = await db.KhachHangs.AnyAsync(
            x => x.maTK != maTk && x.email != null && x.email.ToLower() == email.ToLower(), ct);
        if (emailExists)
        {
            return ServiceResult.Fail("Địa chỉ email này đã được sử dụng bởi một tài khoản khác.", nameof(request.Email));
        }

        var customer = account.KhachHang;
        if (request.NgaySinh.HasValue)
        {
            var birthday = request.NgaySinh.Value.Date;
            if (birthday < new DateTime(1900, 1, 1) || birthday > todayVn)
                return ServiceResult.Fail("Ngày sinh không hợp lệ.", nameof(request.NgaySinh));
            if (customer?.ngaySinh != null && customer.ngaySinh.Value.Date != birthday)
                return ServiceResult.Fail("Ngày sinh đã xác nhận không thể tự thay đổi.", nameof(request.NgaySinh));
            if (customer?.ngaySinh == null && birthday > todayVn.AddYears(-13))
                return ServiceResult.Fail("Khách hàng phải từ 13 tuổi trở lên.", nameof(request.NgaySinh));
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

        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ChangePasswordAsync(int maTk, string matKhauHienTai, string matKhauMoi, CancellationToken ct = default)
    {
        return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
        await ConcurrencyGuard.LockAccountAsync(db, maTk, ct);
        var account = await db.TaiKhoans.FirstOrDefaultAsync(x => x.maTK == maTk, ct);
        if (account is null) return ServiceResult.Fail("Không tìm thấy tài khoản.");

        if (!passwordService.Verify(account, matKhauHienTai))
        {
            return ServiceResult.Fail("Mật khẩu hiện tại không chính xác.");
        }

        if (string.Equals(matKhauHienTai, matKhauMoi, StringComparison.Ordinal))
        {
            return ServiceResult.Fail("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        account.matKhau = passwordService.Hash(account, matKhauMoi);
        account.PhienQuyen++;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
        }, "Tài khoản đang được cập nhật, vui lòng thử lại.", ct: ct);
    }

    public async Task<ServiceResult> SendResetPasswordEmailAsync(string email, string linkTemplate, CancellationToken ct = default)
    {
        var cleanEmail = email.Trim().ToLower();
        var customer = await db.KhachHangs
            .FirstOrDefaultAsync(k => k.email != null && k.email.ToLower() == cleanEmail, ct);

        // Bảo mật: Dù có email hay không thì vẫn trả về OK để chống kẻ xấu dò email
        if (customer == null) return ServiceResult.Ok();

        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var tokenHash = ComputeTokenHash(rawToken);
        var now = _clock.GetUtcNow().UtcDateTime;

        db.MaXacThucs.Add(new MaXacThuc
        {
            MaBam = tokenHash,
            Loai = MaXacThuc.DatLaiMatKhau,
            MaTK = customer.maTK,
            TaoLuc = now,
            HetHan = now + ResetTokenTtl
        });
        await db.SaveChangesAsync(ct);

        var resetLink = string.Format(linkTemplate, rawToken);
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
        if (string.IsNullOrWhiteSpace(token))
        {
            return ServiceResult.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn (chỉ có hiệu lực trong 15 phút). Vui lòng yêu cầu lại.");
        }

        var tokenHash = ComputeTokenHash(token.Trim());
        var now = _clock.GetUtcNow().UtcDateTime;

        if (db.Database.IsRelational())
        {
            return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
            {
            var tokenAccountId = await db.MaXacThucs.AsNoTracking()
                .Where(t => t.Loai == MaXacThuc.DatLaiMatKhau && t.MaBam == tokenHash)
                .Select(t => (int?)t.MaTK).SingleOrDefaultAsync(ct);
            if (!tokenAccountId.HasValue)
                return ServiceResult.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn (chỉ có hiệu lực trong 15 phút). Vui lòng yêu cầu lại.");
            await ConcurrencyGuard.LockAccountAsync(db, tokenAccountId.Value, ct);
            var affected = await db.MaXacThucs
                .Where(t => t.Loai == MaXacThuc.DatLaiMatKhau && t.MaBam == tokenHash && t.DaDungLuc == null && t.HetHan > now)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.DaDungLuc, now), ct);
            if (affected != 1)
            {
                return ServiceResult.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn (chỉ có hiệu lực trong 15 phút). Vui lòng yêu cầu lại.");
            }

            var maTk = await db.MaXacThucs
                .AsNoTracking()
                .Where(t => t.Loai == MaXacThuc.DatLaiMatKhau && t.MaBam == tokenHash)
                .Select(t => t.MaTK)
                .SingleAsync(ct);

            var account = await db.TaiKhoans.FirstOrDefaultAsync(x => x.maTK == maTk, ct);
            if (account is null)
            {
                return ServiceResult.Fail("Tài khoản không tồn tại trong hệ thống.");
            }

            account.matKhau = passwordService.Hash(account, matKhauMoi);
            account.PhienQuyen++;
            await db.SaveChangesAsync(ct);
            return ServiceResult.Ok();
            }, "Tài khoản đang được cập nhật, vui lòng thử lại.", ct: ct);
        }

        int inMemoryMaTk;
        lock (InMemoryResetTokenLock)
        {
            var row = db.MaXacThucs.FirstOrDefault(t => t.Loai == MaXacThuc.DatLaiMatKhau && t.MaBam == tokenHash && t.DaDungLuc == null && t.HetHan > now);
            if (row is null)
            {
                return ServiceResult.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn (chỉ có hiệu lực trong 15 phút). Vui lòng yêu cầu lại.");
            }

            row.DaDungLuc = now;
            inMemoryMaTk = row.MaTK;
            db.SaveChanges();
        }

        var inMemoryAccount = await db.TaiKhoans.FindAsync([inMemoryMaTk], ct);
        if (inMemoryAccount is null)
        {
            return ServiceResult.Fail("Tài khoản không tồn tại trong hệ thống.");
        }

        inMemoryAccount.matKhau = passwordService.Hash(inMemoryAccount, matKhauMoi);
        inMemoryAccount.PhienQuyen++;
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    internal static string ComputeTokenHash(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
}
