using System.Net;
using System.Text.RegularExpressions;
using DoAnLTW.Data;
using DoAnLTW.Infrastructure;
using DoAnLTW.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DoAnLTW.Tests.Controllers;

public class DemoQuickLoginTests
{
    private static WebApplicationFactory<Program> Factory(bool enabled, bool allow = false, string environment = "Testing", bool includeAdmin = false)
    {
        var name = "DemoLogin_" + Guid.NewGuid().ToString("N");
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("https_port", "");
            builder.UseSetting("Demo:QuickLogin:Enabled", enabled.ToString());
            builder.UseSetting("Demo:QuickLogin:AllowOutsideDevelopment", allow.ToString());
            if (includeAdmin) builder.UseSetting("Demo:QuickLogin:Accounts:1", "admin");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(name));
                foreach (var hosted in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList()) services.Remove(hosted);
            });
        });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        db.Database.EnsureCreated();
        db.TaiKhoans.AddRange(
            new TaiKhoan { tenDangNhap = "minhquan", matKhau = "unused", vaiTro = Roles.Customer },
            new TaiKhoan { tenDangNhap = "admin", matKhau = "unused", vaiTro = Roles.Admin },
            new TaiKhoan { tenDangNhap = "outsider", matKhau = "unused", vaiTro = Roles.Customer });
        db.SaveChanges();
        return factory;
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new WebApplicationFactoryClientOptions
    { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    [Fact]
    public async Task Disabled_and_production_without_override_return_404()
    {
        foreach (var (enabled, allow) in new[] { (false, false), (true, false) })
        {
            using var factory = Factory(enabled, allow, "Production");
            using var client = Client(factory);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/demo")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync("/demo/login", new FormUrlEncodedContent([]))).StatusCode);
        }
    }

    [Fact]
    public void Development_configuration_enables_demo()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Demo:QuickLogin:Enabled"] = "true" }).Build();
        var environment = new MockEnvironment { EnvironmentName = "Development" };
        Assert.True(DemoQuickLogin.Enabled(config, environment));
        Assert.Equal(["minhquan"], DemoQuickLogin.Accounts(config));
    }

    [Fact]
    public async Task Enabled_page_and_post_require_allowlist_antiforgery_and_post_method()
    {
        using var factory = Factory(true, true);
        using var client = Client(factory);
        var page = await client.GetAsync("/demo");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        Assert.Contains("minhquan", html);
        Assert.DoesNotContain("outsider", html);
        Assert.DoesNotContain("Vào với vai Quản trị viên", html);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.GetAsync("/demo/login")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/demo/login", new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = "admin" }))).StatusCode);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var cookie = string.Join("; ", page.Headers.GetValues("Set-Cookie").Select(x => x.Split(';')[0]));
        using var invalid = new HttpRequestMessage(HttpMethod.Post, "/demo/login") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = "outsider", ["__RequestVerificationToken"] = token }) };
        invalid.Headers.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalid)).StatusCode);
        using var admin = new HttpRequestMessage(HttpMethod.Post, "/demo/login") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = "admin", ["__RequestVerificationToken"] = token }) };
        admin.Headers.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(admin)).StatusCode);
    }

    [Theory]
    [InlineData("minhquan", "/", true)]
    [InlineData("admin", "/Admin", false)]
    public async Task Demo_sign_in_uses_real_cookie_and_role(string user, string destination, bool customer)
    {
        using var factory = Factory(true, true, includeAdmin: !customer);
        using var client = Client(factory);
        var page = await client.GetAsync("/demo");
        var html = await page.Content.ReadAsStringAsync();
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var csrfCookie = string.Join("; ", page.Headers.GetValues("Set-Cookie").Select(x => x.Split(';')[0]));
        using var post = new HttpRequestMessage(HttpMethod.Post, "/demo/login") { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = user, ["__RequestVerificationToken"] = token }) };
        post.Headers.Add("Cookie", csrfCookie);
        var response = await client.SendAsync(post);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(destination, response.Headers.Location!.OriginalString);
        var authCookie = string.Join("; ", response.Headers.GetValues("Set-Cookie").Select(x => x.Split(';')[0]));
        using var authenticated = new HttpRequestMessage(HttpMethod.Get, customer ? "/Account/Profile" : "/Admin");
        authenticated.Headers.Add("Cookie", authCookie);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(authenticated)).StatusCode);
        if (customer)
        {
            using var admin = new HttpRequestMessage(HttpMethod.Get, "/Admin");
            admin.Headers.Add("Cookie", authCookie);
            var denied = await client.SendAsync(admin);
            Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
            Assert.Contains("AccessDenied", denied.Headers.Location!.OriginalString);
        }
    }

    private sealed class MockEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "";
        public string ContentRootPath { get; set; } = "";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
