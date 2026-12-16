using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class InstallmentAuthorizationTests
{
    private static WebApplicationFactory<Program> CreateFactory(string dbName) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(options => options.UseInMemoryDatabase(dbName));
                var background = services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList();
                foreach (var service in background) services.Remove(service);
            });
        });

    private static async Task<HttpClient> LoginAsync(WebApplicationFactory<Program> factory, string username, string role)
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordService>();
            if (!await db.TaiKhoans.AnyAsync(x => x.tenDangNhap == username))
            {
                var acc = new TaiKhoan { tenDangNhap = username, vaiTro = role, EmailDaXacMinh = true };
                acc.matKhau = hasher.Hash(acc, "TestPass123!");
                db.TaiKhoans.Add(acc);
                await db.SaveChangesAsync();
            }
        }

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var loginGet = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, loginGet.StatusCode);
        var loginHtml = await loginGet.Content.ReadAsStringAsync();
        var token = Regex.Match(loginHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        var loginPost = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["TenDangNhap"] = username,
            ["MatKhau"] = "TestPass123!",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginPost.StatusCode);
        return client;
    }

    private static async Task SeedPlanAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        db.GoiTraGops.Add(new GoiTraGop { SoThang = 6, LaiSuatNamPhanTram = 12m, PhiPhanTram = 2m, KichHoat = true });
        await db.SaveChangesAsync();
    }

    [Fact]
    public void InstallmentController_HasAuthorizeAdminRoleAttribute()
    {
        var attr = typeof(InstallmentController).GetCustomAttribute<AuthorizeAttribute>(inherit: false);
        Assert.NotNull(attr);
        Assert.Equal(Roles.Admin, attr.Roles);
    }

    [Fact]
    public async Task Staff_CannotGetOrPostInstallment_DbUnchanged_AndMenuHidesLink()
    {
        var dbName = $"InstallmentAuth_Staff_{Guid.NewGuid():N}";
        using var factory = CreateFactory(dbName);
        await SeedPlanAsync(factory);

        using var client = await LoginAsync(factory, "staff_inst", Roles.Staff);

        var adminHome = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.OK, adminHome.StatusCode);
        var homeHtml = await adminHome.Content.ReadAsStringAsync();
        Assert.DoesNotContain("/Admin/Installment", homeHtml);
        var token = Regex.Match(homeHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token));

        var getResp = await client.GetAsync("/Admin/Installment");
        Assert.True(
            getResp.StatusCode == HttpStatusCode.Forbidden ||
            (getResp.StatusCode == HttpStatusCode.Redirect && getResp.Headers.Location?.ToString().Contains("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase) == true),
            $"Expected 403 or redirect to AccessDenied, got {(int)getResp.StatusCode} ({getResp.Headers.Location})");

        var postResp = await client.PostAsync("/Admin/Installment", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SoThang"] = "6",
            ["LaiSuat"] = "0",
            ["Phi"] = "0",
            ["KichHoat"] = "false",
            ["__RequestVerificationToken"] = token
        }));
        Assert.True(
            postResp.StatusCode == HttpStatusCode.Forbidden ||
            (postResp.StatusCode == HttpStatusCode.Redirect && postResp.Headers.Location?.ToString().Contains("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase) == true),
            $"Expected 403 or redirect to AccessDenied, got {(int)postResp.StatusCode} ({postResp.Headers.Location})");

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var plan = await verifyDb.GoiTraGops.AsNoTracking().SingleAsync(x => x.SoThang == 6);
        Assert.Equal(12m, plan.LaiSuatNamPhanTram);
        Assert.Equal(2m, plan.PhiPhanTram);
        Assert.True(plan.KichHoat);
    }

    [Fact]
    public async Task Admin_CanSeeMenuLinkAndPostInstallment_UpdatesDb()
    {
        var dbName = $"InstallmentAuth_Admin_{Guid.NewGuid():N}";
        using var factory = CreateFactory(dbName);
        await SeedPlanAsync(factory);

        using var client = await LoginAsync(factory, "admin_inst", Roles.Admin);

        var adminHome = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.OK, adminHome.StatusCode);
        var homeHtml = await adminHome.Content.ReadAsStringAsync();
        Assert.Contains("/Admin/Installment", homeHtml);

        var getResp = await client.GetAsync("/Admin/Installment");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        var getHtml = await getResp.Content.ReadAsStringAsync();
        var token = Regex.Match(getHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        var postResp = await client.PostAsync("/Admin/Installment", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SoThang"] = "6",
            ["LaiSuat"] = "9",
            ["Phi"] = "1",
            ["KichHoat"] = "false",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, postResp.StatusCode);

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var plan = await verifyDb.GoiTraGops.AsNoTracking().SingleAsync(x => x.SoThang == 6);
        Assert.Equal(9m, plan.LaiSuatNamPhanTram);
        Assert.Equal(1m, plan.PhiPhanTram);
        Assert.False(plan.KichHoat);
    }
}
