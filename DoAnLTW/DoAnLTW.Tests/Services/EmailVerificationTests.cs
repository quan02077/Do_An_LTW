using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class EmailVerificationTests
{
    private static async Task<(DoAnLTW.Data.DbContext_TuiXach Db, EmailVerificationService Svc, MutableClock Clock, List<string> Codes)> SetupAsync(bool required = true)
    {
        var db = TestDbContextFactory.Create();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero));
        var codes = new List<string>();
        var queue = new Mock<IOrderEmailQueue>();
        queue.Setup(x => x.TryEnqueueVerification(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string _, string _, string code) => { codes.Add(code); return true; });
        db.TaiKhoans.Add(new TaiKhoan { maTK = 1, tenDangNhap = "an", matKhau = "x", EmailDaXacMinh = false,
            KhachHang = new KhachHang { hoTen = "An", email = "an@example.com", sdt = "0900000001" } });
        await db.SaveChangesAsync();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:RequireEmailVerification"] = required ? "true" : "false" }).Build();
        return (db, new EmailVerificationService(db, config, queue.Object, clock), clock, codes);
    }

    [Fact]
    public async Task FlagDefaultsToOff_AndCodeIsStoredOnlyAsHash()
    {
        var (db, svc, _, codes) = await SetupAsync(required: false);
        Assert.False(svc.IsRequired);
        Assert.True((await svc.IssueAsync(1)).Success);
        var row = await db.MaXacThucs.SingleAsync();
        Assert.Equal(6, codes.Single().Length);
        Assert.DoesNotContain(codes.Single(), new[] { row.MaBam, row.Muoi! });
        Assert.Equal(64, row.MaBam.Length);
        var log = await db.NhatKyEmails.SingleAsync();
        Assert.Equal("a*@example.com", log.NguoiNhan);
        Assert.DoesNotContain(codes.Single(), log.TrangThai + log.Loai + log.NguoiNhan);
    }

    [Fact]
    public async Task CorrectCode_VerifiesOnce_AndCannotBeReused()
    {
        var (db, svc, _, codes) = await SetupAsync();
        await svc.IssueAsync(1);
        Assert.True((await svc.VerifyAsync("an", codes[0])).Success);
        Assert.True((await db.TaiKhoans.AsNoTracking().SingleAsync()).EmailDaXacMinh);
        Assert.False((await svc.VerifyAsync("an", codes[0])).Success);
    }

    [Fact]
    public async Task WrongCodeFiveTimes_LocksEvenTheCorrectCode()
    {
        var (_, svc, _, codes) = await SetupAsync();
        await svc.IssueAsync(1);
        var wrong = codes[0] == "000000" ? "111111" : "000000";
        for (var i = 0; i < EmailVerificationService.MaxAttempts; i++) Assert.False((await svc.VerifyAsync("an", wrong)).Success);
        Assert.False((await svc.VerifyAsync("an", codes[0])).Success);
    }

    [Fact]
    public async Task ExpiredCodeIsRejected_AndResendHasSixtySecondCooldown()
    {
        var (db, svc, clock, codes) = await SetupAsync();
        await svc.IssueAsync(1);
        Assert.False((await svc.IssueAsync(1)).Success); // chưa đủ 60 giây
        clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True((await svc.IssueAsync(1)).Success);
        Assert.Equal(2, codes.Count);
        Assert.Single(await db.MaXacThucs.Where(x => x.Loai == MaXacThuc.XacMinhEmail).ToListAsync());
        clock.Advance(EmailVerificationService.Ttl + TimeSpan.FromSeconds(1));
        Assert.False((await svc.VerifyAsync("an", codes[1])).Success);
    }

    [Fact]
    public async Task UnknownUserAndBadFormat_GetGenericAnswer()
    {
        var (_, svc, _, _) = await SetupAsync();
        Assert.Equal(EmailVerificationService.Generic, (await svc.VerifyAsync("khong-co", "123456")).Error);
        Assert.Equal(EmailVerificationService.Generic, (await svc.VerifyAsync("an", "abc")).Error);
        Assert.True((await svc.IssueByUserNameAsync("khong-co")).Success); // không lộ tài khoản có tồn tại
    }

    [SqlServerFact]
    public async Task ConcurrentGuesses_NeverExceedFiveAttempts()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var customer = await env.AddCustomerAsync();
        int maTk;
        await using (var db = env.NewContext())
        {
            var acc = await db.TaiKhoans.SingleAsync(x => x.KhachHang!.maKH == customer);
            acc.EmailDaXacMinh = false; await db.SaveChangesAsync(); maTk = acc.maTK;
        }
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:RequireEmailVerification"] = "true" }).Build();
        var queue = new Mock<IOrderEmailQueue>(); queue.Setup(x => x.TryEnqueueVerification(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(true);
        string user;
        await using (var db = env.NewContext()) user = (await db.TaiKhoans.SingleAsync(x => x.maTK == maTk)).tenDangNhap;
        await using (var db = env.NewContext()) await new EmailVerificationService(db, config, queue.Object).IssueAsync(maTk, true);
        await Task.WhenAll(Enumerable.Range(0, 20).Select(async i =>
        {
            await using var db = env.NewContext();
            await new EmailVerificationService(db, config, queue.Object).VerifyAsync(user, (i % 10).ToString("D6"));
        }));
        await using var verify = env.NewContext();
        Assert.True((await verify.MaXacThucs.SingleAsync()).SoLanThu <= EmailVerificationService.MaxAttempts);
    }
}
