using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Tests.Services;

public class ExternalLoginSqlServerTests
{
    [SqlServerFact]
    public async Task NewAndExistingVerifiedEmail_UseOneAccountAndTrimLongName()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        await using var db = env.NewContext();
        var service = new ExternalLoginService(db, new PasswordService());
        var first = await service.ResolveAsync("  Google@example.com ", true, new string('A', 120));
        Assert.True(first.Success);
        Assert.Equal(Roles.Customer, first.Value!.vaiTro);
        Assert.True(first.Value.EmailDaXacMinh);
        Assert.Equal(100, (await db.KhachHangs.SingleAsync()).hoTen.Length);
        db.ChangeTracker.Clear();
        var second = await service.ResolveAsync("google@EXAMPLE.com", true, "Other");
        Assert.Equal(first.Value.maTK, second.Value!.maTK);
        Assert.Equal(1, await db.TaiKhoans.CountAsync());
        Assert.Equal(1, await db.KhachHangs.CountAsync());
    }

    [SqlServerFact]
    public async Task UnverifiedAndMissingGoogleEmail_AreRejected()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        await using var db = env.NewContext();
        var service = new ExternalLoginService(db, new PasswordService());
        Assert.False((await service.ResolveAsync(null, true, null)).Success);
        Assert.False((await service.ResolveAsync("new@example.com", false, null)).Success);
        db.TaiKhoans.Add(new TaiKhoan { tenDangNhap = "pending", matKhau = "x", EmailDaXacMinh = false,
            KhachHang = new KhachHang { hoTen = "Pending", email = "pending@example.com" } });
        await db.SaveChangesAsync();
        Assert.Equal(ExternalLoginService.Unverified, (await service.ResolveAsync("pending@example.com", true, null)).Error);
        Assert.Equal(1, await db.TaiKhoans.CountAsync());
    }

    [SqlServerFact]
    public async Task StaffEmail_KeepsRole()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        await using var db = env.NewContext();
        db.TaiKhoans.Add(new TaiKhoan { tenDangNhap = "staff", matKhau = "x", vaiTro = Roles.Staff,
            KhachHang = new KhachHang { hoTen = "Staff", email = "staff@example.com" } });
        await db.SaveChangesAsync();
        var result = await new ExternalLoginService(db, new PasswordService()).ResolveAsync(" STAFF@example.com ", true, null);
        Assert.Equal(Roles.Staff, result.Value!.vaiTro);
        Assert.Equal(1, await db.TaiKhoans.CountAsync());
    }

    [SqlServerFact]
    public async Task ConcurrentCallbacks_CreateOneAccount()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        async Task<int> Resolve()
        {
            await using var db = env.NewContext();
            var result = await new ExternalLoginService(db, new PasswordService()).ResolveAsync("race.google@example.com", true, "Race");
            Assert.True(result.Success);
            return result.Value!.maTK;
        }
        var ids = await Task.WhenAll(Task.Run(Resolve), Task.Run(Resolve));
        Assert.Equal(ids[0], ids[1]);
        await using var verify = env.NewContext();
        Assert.Equal(1, await verify.TaiKhoans.CountAsync());
        Assert.Equal(1, await verify.KhachHangs.CountAsync());
    }
}
