using System.Net;
using DoAnLTW.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DoAnLTW.Tests.Controllers;

public class GoogleLoginDisabledTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("<điền-khi-deploy>", "<điền-khi-deploy>")]
    [InlineData("real-id.apps.googleusercontent.com", "<điền-khi-deploy>")]
    public async Task MissingOrPlaceholderKeys_HidesButtonAndReturns404(string clientId, string clientSecret)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Authentication:Google:ClientId", clientId);
            builder.UseSetting("Authentication:Google:ClientSecret", clientSecret);
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase("GoogleDisabled_" + Guid.NewGuid().ToString("N")));
                foreach (var hosted in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList()) services.Remove(hosted);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        var login = await client.GetAsync("/Account/Login?returnUrl=https://evil.example/");
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var html = await login.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Đăng nhập bằng Google", html);
        Assert.DoesNotContain("https://evil.example/", html);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync("/Account/GoogleLogin", new FormUrlEncodedContent([]))).StatusCode);
    }
}
