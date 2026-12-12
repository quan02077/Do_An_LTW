using System.Security.Claims;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class CurrentCustomerServiceTests
{
    [Fact]
    public async Task GetCustomerIdAsync_CachesResultPerScopedInstance()
    {
        var dbName = Guid.NewGuid().ToString();
        using var db = TestDbContextFactory.Create(dbName);
        db.KhachHangs.Add(new KhachHang { maKH = 42, maTK = 7, hoTen = "Khách Test" });
        db.SaveChanges();

        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "7")], "TestAuth"))
            }
        };

        var scoped = new CurrentCustomerService(accessor, db);
        Assert.Equal(42, await scoped.GetCustomerIdAsync());

        // Xóa khách trong DB bằng context khác để chứng minh lần gọi tiếp theo đọc từ cache request.
        using (var other = TestDbContextFactory.Create(dbName))
        {
            other.KhachHangs.Remove(other.KhachHangs.Single());
            other.SaveChanges();
        }

        Assert.Equal(42, await scoped.GetCustomerIdAsync());
        Assert.Equal(42, await scoped.GetRequiredCustomerIdAsync());

        // Instance mới (request mới) phải truy vấn lại và thấy null.
        var nextRequest = new CurrentCustomerService(accessor, db);
        Assert.Null(await nextRequest.GetCustomerIdAsync());
    }

    [Fact]
    public async Task GetCustomerIdAsync_CachesNullWhenUnauthenticated()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách Test" });
        db.SaveChanges();

        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var service = new CurrentCustomerService(accessor, db);

        Assert.Null(await service.GetCustomerIdAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetRequiredCustomerIdAsync());
    }
}
