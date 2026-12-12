using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace DoAnLTW.Tests.Services;

public class ResetTokenRaceTests
{
    [Fact]
    public async Task SameResetTokenUsedInParallel_OnlyOneRequestSucceeds()
    {
        var dbName = Guid.NewGuid().ToString();
        await using (var seed = TestDbContextFactory.Create(dbName))
        {
            seed.TaiKhoans.Add(new TaiKhoan { maTK = 1, tenDangNhap = "a", matKhau = "x", vaiTro = Roles.Customer });
            await seed.SaveChangesAsync();
        }
        var cache = new MemoryCache(new MemoryCacheOptions());

        for (var round = 0; round < 50; round++)
        {
            var token = Guid.NewGuid().ToString("N");
            cache.Set($"{AppConstants.CacheKeys.PasswordResetPrefix}{token}", 1, TimeSpan.FromMinutes(15));

            async Task<bool> Reset()
            {
                await using var db = TestDbContextFactory.Create(dbName);
                var service = new AccountService(db, new PasswordService(), Mock.Of<IEmailService>(), cache);
                return (await service.ResetPasswordWithTokenAsync(token, "MatKhauMoi123")).Success;
            }

            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(Reset)));
            Assert.Equal(1, results.Count(x => x));
        }
    }
}
