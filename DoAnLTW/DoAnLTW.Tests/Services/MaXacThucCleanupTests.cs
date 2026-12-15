using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Tests.Services;

public class MaXacThucCleanupTests
{
    [Fact]
    public async Task RemovesUsedAndExpiredRowsButRetainsRecentOtp()
    {
        await using var db = TestDbContextFactory.Create();
        db.TaiKhoans.Add(new TaiKhoan { maTK = 1, tenDangNhap = "cleanup", matKhau = "x", vaiTro = Roles.Customer });
        await db.SaveChangesAsync();
        var now = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
        db.MaXacThucs.AddRange(
            new MaXacThuc { MaTK = 1, Loai = MaXacThuc.XacMinhEmail, MaBam = "otp", Muoi = "salt", TaoLuc = now.AddMinutes(-11), HetHan = now.AddMinutes(-1) },
            new MaXacThuc { MaTK = 1, Loai = MaXacThuc.DatLaiMatKhau, MaBam = "expired", TaoLuc = now.AddMinutes(-20), HetHan = now.AddMinutes(-1) },
            new MaXacThuc { MaTK = 1, Loai = MaXacThuc.DatLaiMatKhau, MaBam = "used", TaoLuc = now, HetHan = now.AddMinutes(15), DaDungLuc = now },
            new MaXacThuc { MaTK = 1, Loai = MaXacThuc.DatLaiMatKhau, MaBam = "active", TaoLuc = now, HetHan = now.AddMinutes(15) });
        await db.SaveChangesAsync();
        Assert.Equal(2, await MaXacThucCleanupService.CleanupAsync(db, now));
        Assert.Equal(2, await db.MaXacThucs.CountAsync());
        Assert.Equal(2, await MaXacThucCleanupService.CleanupAsync(db, now.AddHours(25)));
    }
}
