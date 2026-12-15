using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DoAnLTW.Tests.Services;

public class ResetTokenRaceTests
{
    [Fact]
    public async Task SameResetTokenUsedInParallel_OnlyOneRequestSucceeds_AndStoresOnlySha256Hash()
    {
        var dbName = Guid.NewGuid().ToString();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        await using (var seed = TestDbContextFactory.Create(dbName))
        {
            var tk = new TaiKhoan { maTK = 1, tenDangNhap = "a", matKhau = "x", vaiTro = Roles.Customer };
            seed.TaiKhoans.Add(tk);
            seed.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "A", email = "a@test.local" });
            await seed.SaveChangesAsync();
        }

        for (var round = 0; round < 30; round++)
        {
            string? capturedToken = null;
            var email = new Mock<IEmailService>();
            email.Setup(x => x.SendPasswordResetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>((_, _, link, _) => capturedToken = link.Split("token=").Last())
                .Returns(Task.CompletedTask);

            await using (var sendDb = TestDbContextFactory.Create(dbName))
            {
                var sender = new AccountService(sendDb, new PasswordService(), email.Object, timeProvider: clock);
                var sendRes = await sender.SendResetPasswordEmailAsync("a@test.local", "https://shop.local/reset?token={0}");
                Assert.True(sendRes.Success);
            }

            Assert.False(string.IsNullOrWhiteSpace(capturedToken));

            await using (var checkDb = TestDbContextFactory.Create(dbName))
            {
                var expectedHash = AccountService.ComputeTokenHash(capturedToken!);
                var row = await checkDb.MaXacThucs.SingleAsync(t => t.MaBam == expectedHash);
                Assert.NotEqual(capturedToken, row.MaBam);
                Assert.Equal(64, row.MaBam.Length);
                Assert.Null(row.DaDungLuc);
            }

            async Task<bool> Reset()
            {
                await using var db = TestDbContextFactory.Create(dbName);
                var service = new AccountService(db, new PasswordService(), Mock.Of<IEmailService>(), timeProvider: clock);
                return (await service.ResetPasswordWithTokenAsync(capturedToken!, "MatKhauMoi123")).Success;
            }

            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(Reset)));
            Assert.Equal(1, results.Count(x => x));
        }
    }

    [Fact]
    public async Task ExpiredResetToken_IsRejected_AndCleanedUp()
    {
        var dbName = Guid.NewGuid().ToString();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        string? rawToken = null;

        await using (var db = TestDbContextFactory.Create(dbName))
        {
            db.TaiKhoans.Add(new TaiKhoan { maTK = 1, tenDangNhap = "b", matKhau = "x", vaiTro = Roles.Customer });
            db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "B", email = "b@test.local" });
            await db.SaveChangesAsync();

            var email = new Mock<IEmailService>();
            email.Setup(x => x.SendPasswordResetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>((_, _, link, _) => rawToken = link.Split("token=").Last())
                .Returns(Task.CompletedTask);

            var svc = new AccountService(db, new PasswordService(), email.Object, timeProvider: clock);
            await svc.SendResetPasswordEmailAsync("b@test.local", "https://shop.local/reset?token={0}");

            clock.Advance(TimeSpan.FromMinutes(16));
            var expiredRes = await svc.ResetPasswordWithTokenAsync(rawToken!, "NewPass123!");
            Assert.False(expiredRes.Success);

            var removed = await MaXacThucCleanupService.CleanupAsync(db, clock.GetUtcNow().UtcDateTime);
            Assert.Equal(1, removed);
            Assert.Empty(await db.MaXacThucs.ToListAsync());
        }
    }

    [SqlServerFact]
    public async Task SameResetTokenUsedInParallel_OnRealSqlServer_ExactlyOneWins_SurvivesAcrossInstances()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        var passwordService = new PasswordService();
        int maTk;

        await using (var seed = env.NewContext())
        {
            var tk = new TaiKhoan { tenDangNhap = "reset_user", vaiTro = Roles.Customer };
            tk.matKhau = passwordService.Hash(tk, "OldPass123!");
            seed.TaiKhoans.Add(tk);
            await seed.SaveChangesAsync();
            seed.KhachHangs.Add(new KhachHang { maTK = tk.maTK, hoTen = "Reset User", email = "reset@test.local" });
            await seed.SaveChangesAsync();
            maTk = tk.maTK;
        }

        for (var round = 0; round < 10; round++)
        {
            string? capturedToken = null;
            var email = new Mock<IEmailService>();
            email.Setup(x => x.SendPasswordResetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>((_, _, link, _) => capturedToken = link.Split("token=").Last())
                .Returns(Task.CompletedTask);

            await using (var sendDb = env.NewContext())
            {
                var sender = new AccountService(sendDb, passwordService, email.Object, timeProvider: clock);
                await sender.SendResetPasswordEmailAsync("reset@test.local", "https://shop.local/reset?token={0}");
            }

            Assert.False(string.IsNullOrWhiteSpace(capturedToken));
            var hash = AccountService.ComputeTokenHash(capturedToken!);

            // Mô phỏng nhiều instance độc lập (không dùng chung IMemoryCache hay lock RAM)
            var ready = new CountdownEvent(8);
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var tasks = Enumerable.Range(0, 8).Select(i => Task.Run(async () =>
            {
                await using var db = env.NewContext();
                var svc = new AccountService(db, passwordService, Mock.Of<IEmailService>(), timeProvider: clock);
                ready.Signal();
                await start.Task;
                return (await svc.ResetPasswordWithTokenAsync(capturedToken!, $"Pass_{round}_{i}!")).Success;
            })).ToArray();

            Assert.True(ready.Wait(TimeSpan.FromSeconds(5)));
            start.SetResult();
            var outcomes = await Task.WhenAll(tasks);

            Assert.Equal(1, outcomes.Count(x => x));

            await using var verify = env.NewContext();
            var tokenRow = await verify.MaXacThucs.SingleAsync(t => t.MaBam == hash);
            Assert.NotNull(tokenRow.DaDungLuc);
            Assert.NotEqual(capturedToken, tokenRow.MaBam);

            // Dùng lại lần nữa sau khi đã tiêu thụ -> phải từ chối
            var replaySvc = new AccountService(verify, passwordService, Mock.Of<IEmailService>(), timeProvider: clock);
            Assert.False((await replaySvc.ResetPasswordWithTokenAsync(capturedToken!, "ReplayPass123!")).Success);
        }

        // Kiểm dọn token đã dùng / hết hạn bằng SQL ExecuteDeleteAsync
        await using (var cleanupDb = env.NewContext())
        {
            var cleanupSvc = new AccountService(cleanupDb, passwordService, Mock.Of<IEmailService>(), timeProvider: clock);
            var cleaned = await MaXacThucCleanupService.CleanupAsync(cleanupDb, clock.GetUtcNow().UtcDateTime);
            Assert.Equal(10, cleaned);
            Assert.Equal(0, await cleanupDb.MaXacThucs.CountAsync());
        }
    }
}
