using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DoAnLTW.Tests.Services;

public class AccountProfileRaceSqlServerTests
{
    [SqlServerFact]
    public async Task TwoConcurrentFirstTimeProfileCreates_ProduceExactlyOneCustomerWithoutFalseEmailError()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        var passwordService = new PasswordService();

        for (var round = 0; round < 5; round++)
        {
            int maTk;
            await using (var seed = env.NewContext())
            {
                var tk = new TaiKhoan { tenDangNhap = $"first_prof_{round}", vaiTro = Roles.Customer };
                tk.matKhau = passwordService.Hash(tk, "123456");
                seed.TaiKhoans.Add(tk);
                await seed.SaveChangesAsync();
                maTk = tk.maTK;
            }

            var ready = new CountdownEvent(2);
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<ServiceResult> Submit(string fullName)
            {
                await using var db = env.NewContext();
                var svc = new AccountService(db, passwordService, Mock.Of<IEmailService>(), timeProvider: clock);
                var req = new ProfileViewModel
                {
                    HoTen = fullName,
                    Email = $"first_prof_{round}@test.local",
                    SoDienThoai = "0901234567",
                    DiaChi = "Quận 1, TP.HCM",
                    NgaySinh = new DateTime(1999, 6, 15)
                };
                ready.Signal();
                await start.Task;
                return await svc.UpdateProfileAsync(maTk, req);
            }

            var t1 = Task.Run(() => Submit("Nguyễn Văn A"));
            var t2 = Task.Run(() => Submit("Nguyễn Văn B"));
            Assert.True(ready.Wait(TimeSpan.FromSeconds(5)));
            start.SetResult();

            var results = await Task.WhenAll(t1, t2);
            Assert.All(results, r => Assert.True(r.Success, r.Error));

            await using var verify = env.NewContext();
            var rows = await verify.KhachHangs.Where(k => k.maTK == maTk).ToListAsync();
            Assert.Single(rows);
            Assert.Equal(new DateTime(1999, 6, 15), rows[0].ngaySinh);
        }
    }

    [SqlServerFact]
    public async Task TwoConcurrentDifferentBirthdays_OnlyFirstSucceeds_SecondGetsImmutableError()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        var passwordService = new PasswordService();

        for (var round = 0; round < 10; round++)
        {
            int maTk;
            await using (var seed = env.NewContext())
            {
                var tk = new TaiKhoan { tenDangNhap = $"bday_race_{round}", vaiTro = Roles.Customer };
                tk.matKhau = passwordService.Hash(tk, "123456");
                seed.TaiKhoans.Add(tk);
                await seed.SaveChangesAsync();
                seed.KhachHangs.Add(new KhachHang
                {
                    maTK = tk.maTK,
                    hoTen = "Khách",
                    email = $"bday_race_{round}@test.local",
                    sdt = "0901234567"
                });
                await seed.SaveChangesAsync();
                maTk = tk.maTK;
            }

            var ready = new CountdownEvent(2);
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<ServiceResult> Submit(DateTime dob)
            {
                await using var db = env.NewContext();
                var svc = new AccountService(db, passwordService, Mock.Of<IEmailService>(), timeProvider: clock);
                var req = new ProfileViewModel
                {
                    HoTen = "Khách",
                    Email = $"bday_race_{round}@test.local",
                    SoDienThoai = "0901234567",
                    NgaySinh = dob
                };
                ready.Signal();
                await start.Task;
                return await svc.UpdateProfileAsync(maTk, req);
            }

            var d1 = new DateTime(1998, 5, 10);
            var d2 = new DateTime(2000, 11, 20);
            var t1 = Task.Run(() => Submit(d1));
            var t2 = Task.Run(() => Submit(d2));
            Assert.True(ready.Wait(TimeSpan.FromSeconds(5)));
            start.SetResult();

            var results = await Task.WhenAll(t1, t2);
            Assert.Equal(1, results.Count(r => r.Success));
            var failed = Assert.Single(results, r => !r.Success);
            Assert.Contains("không thể tự thay đổi", failed.Error);

            await using var verify = env.NewContext();
            var saved = await verify.KhachHangs.SingleAsync(k => k.maTK == maTk);
            Assert.True(saved.ngaySinh == d1 || saved.ngaySinh == d2);
        }
    }
}
