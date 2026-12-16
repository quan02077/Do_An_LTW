using System.Security.Cryptography;
using System.Text;
using DoAnLTW.Data;
using DoAnLTW.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Services;

public interface IEmailVerificationService
{
    bool IsRequired { get; }
    Task<ServiceResult> IssueAsync(int maTk, bool ignoreCooldown = false, CancellationToken ct = default);
    Task<ServiceResult> IssueByUserNameAsync(string tenDangNhap, CancellationToken ct = default);
    Task<ServiceResult> VerifyAsync(string tenDangNhap, string code, CancellationToken ct = default);
    Task<List<NhatKyEmail>> GetLogsAsync(int take, CancellationToken ct = default);
}

/// <summary>
/// OTP 6 số, hết hạn 10 phút, tối đa 5 lần thử, gửi lại cách nhau 60 giây. Mọi bước chạy trong giao tác Serializable
/// và giữ khóa theo tài khoản nên gửi lại/nhập mã song song không vượt giới hạn. Thông báo lỗi chung, không lộ tài khoản có tồn tại.
/// </summary>
public sealed class EmailVerificationService(DbContext_TuiXach db, IConfiguration config, IOrderEmailQueue queue, TimeProvider? timeProvider = null) : IEmailVerificationService
{
    public const int CodeLength = 6;
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    public const int MaxAttempts = 5;
    public const string Generic = "Mã không hợp lệ hoặc đã hết hạn. Bạn có thể yêu cầu gửi lại mã mới.";
    private const string Busy = "Hệ thống đang bận, vui lòng thử lại sau ít giây.";

    private DateTime UtcNow => (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;
    public bool IsRequired => config.GetValue("Auth:RequireEmailVerification", false);

    internal static string Hash(string code, string salt)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(salt));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(code)));
    }

    internal static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at <= 1 ? "***" : email[0] + new string('*', Math.Min(at - 1, 6)) + email[at..];
    }

    public async Task<ServiceResult> IssueByUserNameAsync(string tenDangNhap, CancellationToken ct = default)
    {
        var clean = (tenDangNhap ?? string.Empty).Trim();
        if (clean.Length == 0 || clean.Length > 50) return ServiceResult.Ok();
        var id = await db.TaiKhoans.AsNoTracking().Where(x => x.tenDangNhap == clean && !x.EmailDaXacMinh)
            .Select(x => (int?)x.maTK).FirstOrDefaultAsync(ct);
        return id is null ? ServiceResult.Ok() : await IssueAsync(id.Value, false, ct);
    }

    public async Task<ServiceResult> IssueAsync(int maTk, bool ignoreCooldown = false, CancellationToken ct = default)
    {
        string? code = null, email = null, name = null;
        var tooSoon = false;
        await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            code = email = name = null; tooSoon = false;
            await ConcurrencyGuard.LockAccountAsync(db, maTk, ct);
            var info = await db.TaiKhoans.AsNoTracking().Where(x => x.maTK == maTk && !x.EmailDaXacMinh)
                .Select(x => new { x.KhachHang!.email, x.KhachHang.hoTen }).FirstOrDefaultAsync(ct);
            if (info?.email is null) return;
            var now = UtcNow;
            var row = await db.MaXacThucs.SingleOrDefaultAsync(x => x.MaTK == maTk && x.Loai == MaXacThuc.XacMinhEmail, ct);
            if (row is not null && !ignoreCooldown && row.TaoLuc > now - ResendCooldown) { tooSoon = true; return; }
            var plain = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D" + CodeLength);
            var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            row ??= db.MaXacThucs.Add(new MaXacThuc { MaTK = maTk, Loai = MaXacThuc.XacMinhEmail }).Entity;
            row.Muoi = salt; row.MaBam = Hash(plain, salt); row.HetHan = now + Ttl; row.SoLanThu = 0; row.DaDungLuc = null; row.TaoLuc = now;
            await db.SaveChangesAsync(ct);
            code = plain; email = info.email; name = info.hoTen;
        }, Busy, null, ct);

        if (tooSoon) return ServiceResult.Fail("Bạn vừa yêu cầu mã. Vui lòng đợi 60 giây trước khi gửi lại.");
        if (code is null || email is null) return ServiceResult.Ok();
        var queued = queue.TryEnqueueVerification(email, name ?? string.Empty, code);
        db.NhatKyEmails.Add(new NhatKyEmail { Loai = "XacMinhEmail", TrangThai = queued ? "Đã xếp hàng" : "Hàng đợi đầy", NguoiNhan = Mask(email), Luc = UtcNow });
        await db.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> VerifyAsync(string tenDangNhap, string code, CancellationToken ct = default)
    {
        code = (code ?? string.Empty).Trim();
        if (code.Length != CodeLength || !code.All(char.IsAsciiDigit)) return ServiceResult.Fail(Generic);
        var maTk = await db.TaiKhoans.AsNoTracking().Where(x => x.tenDangNhap == tenDangNhap).Select(x => (int?)x.maTK).FirstOrDefaultAsync(ct);
        if (maTk is null) return ServiceResult.Fail(Generic);
        return await ConcurrencyGuard.RunSerializableAsync(db, async () =>
        {
            await ConcurrencyGuard.LockAccountAsync(db, maTk.Value, ct);
            var row = await db.MaXacThucs.SingleOrDefaultAsync(x => x.MaTK == maTk.Value && x.Loai == MaXacThuc.XacMinhEmail, ct);
            var now = UtcNow;
            if (row is null || row.DaDungLuc != null || row.HetHan < now || row.SoLanThu >= MaxAttempts) return ServiceResult.Fail(Generic);
            row.SoLanThu++; // đếm lần thử trước khi so sánh và lưu kể cả khi sai: giao tác vẫn commit
            var ok = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(row.MaBam), Encoding.ASCII.GetBytes(Hash(code, row.Muoi!)));
            if (ok)
            {
                row.DaDungLuc = now;
                var account = await db.TaiKhoans.SingleAsync(x => x.maTK == maTk.Value, ct);
                account.EmailDaXacMinh = true;
            }
            await db.SaveChangesAsync(ct);
            return ok ? ServiceResult.Ok() : ServiceResult.Fail(row.SoLanThu >= MaxAttempts ? "Bạn đã nhập sai quá 5 lần. Vui lòng yêu cầu gửi mã mới." : Generic);
        }, Busy, null, ct);
    }

    public Task<List<NhatKyEmail>> GetLogsAsync(int take, CancellationToken ct = default) =>
        db.NhatKyEmails.AsNoTracking().OrderByDescending(x => x.Id).Take(Math.Clamp(take, 1, 500)).ToListAsync(ct);
}
