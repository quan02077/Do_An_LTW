using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Data;
using DoAnLTW.Hubs;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Controllers;

public class PermissionRevocationTests
{
    private static WebApplicationFactory<Program> CreateCookieFactory(string dbName, Action<DbContext_TuiXach> seed)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
                foreach (var hosted in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList())
                {
                    services.Remove(hosted);
                }
            });
        });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        db.Database.EnsureCreated();
        seed(db);
        db.SaveChanges();
        return factory;
    }

    private static async Task<string> LoginAndGetCookieAsync(HttpClient client, string username, string password)
    {
        using var get = await client.GetAsync("/Account/Login");
        var html = await get.Content.ReadAsStringAsync();
        var token = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
        var cookies = get.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]).ToList();

        using var post = new HttpRequestMessage(HttpMethod.Post, "/Account/Login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["TenDangNhap"] = username,
                ["MatKhau"] = password
            })
        };
        post.Headers.Add("Cookie", string.Join("; ", cookies));

        using var resp = await client.SendAsync(post);
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);

        var authCookies = resp.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]).ToList();
        return string.Join("; ", cookies.Concat(authCookies));
    }

    [Fact]
    public async Task RevokingStaffRole_ImmediatelyInvalidatesCookieOnAdminChatAndHandoffEndpoints()
    {
        var dbName = "RevokeRole_" + Guid.NewGuid().ToString("N");
        var passwordService = new PasswordService();
        int staffId = 0;

        using var factory = CreateCookieFactory(dbName, db =>
        {
            var staff = new TaiKhoan { tenDangNhap = "nv_demo", vaiTro = Roles.Staff, PhienQuyen = 1 };
            staff.matKhau = passwordService.Hash(staff, "123456");
            db.TaiKhoans.Add(staff);
            db.SaveChanges();
            staffId = staff.maTK;
        });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
            BaseAddress = new Uri("https://localhost")
        });

        var staffCookie = await LoginAndGetCookieAsync(client, "nv_demo", "123456");

        // Trước khi gỡ quyền: vào được /Admin và /api/support-chat/conversations
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/Admin"))
        {
            req.Headers.Add("Cookie", staffCookie);
            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }

        // Admin gỡ quyền nhân viên -> PhienQuyen tăng lên 2
        using (var scope = factory.Services.CreateScope())
        {
            var roles = scope.ServiceProvider.GetRequiredService<IRoleManagementService>();
            await roles.SetStaffAsync(staffId, staff: false);

            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            var updated = await db.TaiKhoans.SingleAsync(x => x.maTK == staffId);
            Assert.Equal(Roles.Customer, updated.vaiTro);
            Assert.Equal(2, updated.PhienQuyen);
        }

        // Ngay sau khi gỡ quyền: cookie cũ bị từ chối và đăng xuất ngay lập tức
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/Admin"))
        {
            req.Headers.Add("Cookie", staffCookie);
            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Contains("/Account/Login", res.Headers.Location?.ToString() ?? string.Empty);
        }

        using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/support-chat/conversations"))
        {
            req.Headers.Add("Cookie", staffCookie);
            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }

        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/chat/handoff")
        {
            Content = new StringContent("{\"history\":[{\"role\":\"user\",\"content\":\"xin chao\"}]}", Encoding.UTF8, "application/json")
        })
        {
            req.Headers.Add("Cookie", staffCookie);
            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        }
    }

    [Fact]
    public async Task ChangingPassword_IncrementsPhienQuyen_AndImmediatelyRejectsStaleCookies()
    {
        var dbName = "RevokePwd_" + Guid.NewGuid().ToString("N");
        var passwordService = new PasswordService();
        int userId = 0;

        using var factory = CreateCookieFactory(dbName, db =>
        {
            var tk = new TaiKhoan { tenDangNhap = "kh_pwd", vaiTro = Roles.Customer, PhienQuyen = 1 };
            tk.matKhau = passwordService.Hash(tk, "OldPass123");
            db.TaiKhoans.Add(tk);
            db.SaveChanges();
            db.KhachHangs.Add(new KhachHang { maTK = tk.maTK, hoTen = "Khách", email = "kh_pwd@test.local" });
            userId = tk.maTK;
        });

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
            BaseAddress = new Uri("https://localhost")
        });

        var oldCookie = await LoginAndGetCookieAsync(client, "kh_pwd", "OldPass123");

        using (var req = new HttpRequestMessage(HttpMethod.Get, "/Account/Profile"))
        {
            req.Headers.Add("Cookie", oldCookie);
            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var accountService = scope.ServiceProvider.GetRequiredService<IAccountService>();
            var res = await accountService.ChangePasswordAsync(userId, "OldPass123", "NewPass456");
            Assert.True(res.Success);
        }

        using (var req = new HttpRequestMessage(HttpMethod.Get, "/Account/Profile"))
        {
            req.Headers.Add("Cookie", oldCookie);
            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
            Assert.Contains("/Account/Login", res.Headers.Location?.ToString() ?? string.Empty);
        }
    }

    [Fact]
    public async Task AlreadyConnectedSupportChatHub_ImmediatelyRejectsDemotedStaff()
    {
        var dbName = "RevokeHub_" + Guid.NewGuid().ToString("N");
        await using var db = TestDbContextFactory.Create(dbName);
        var staff = new TaiKhoan { maTK = 10, tenDangNhap = "nv_hub", matKhau = "x", vaiTro = Roles.Staff, PhienQuyen = 1 };
        var customerAcc = new TaiKhoan { maTK = 11, tenDangNhap = "kh_hub", matKhau = "x", vaiTro = Roles.Customer, PhienQuyen = 1 };
        db.TaiKhoans.AddRange(staff, customerAcc);
        db.KhachHangs.Add(new KhachHang { maKH = 20, maTK = 11, hoTen = "Khách Hub" });
        await db.SaveChangesAsync();

        var service = new SupportChatService(db);
        var presence = new StaffPresenceTracker(
            Mock.Of<IHubContext<SupportChatHub>>(),
            new ConfigurationBuilder().Build(),
            NullLogger<StaffPresenceTracker>.Instance);
        var hub = new SupportChatHub(service, new SupportChatRateGate(TimeProvider.System), presence, new AccountConnectionTracker(), NullLogger<SupportChatHub>.Instance);

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "10"),
            new Claim(ClaimTypes.Name, "nv_hub"),
            new Claim(ClaimTypes.Role, Roles.Staff),
            new Claim(TaiKhoan.PermissionVersionClaim, "1")
        ], "Cookies"));

        var aborted = false;
        var hubContext = new Mock<HubCallerContext>();
        hubContext.SetupGet(x => x.ConnectionId).Returns("conn-staff-1");
        hubContext.SetupGet(x => x.User).Returns(principal);
        hubContext.SetupGet(x => x.ConnectionAborted).Returns(CancellationToken.None);
        hubContext.Setup(x => x.Abort()).Callback(() => aborted = true);

        var groups = new Mock<IGroupManager>();
        hub.Context = hubContext.Object;
        hub.Groups = groups.Object;

        // Gỡ quyền nhân viên trong DB trong khi kết nối WebSocket vẫn đang mở
        var roleMgmt = new RoleManagementService(db);
        await roleMgmt.SetStaffAsync(10, staff: false);

        await Assert.ThrowsAsync<HubException>(() => hub.SendToCustomer(20, "Xin chào"));
        Assert.True(aborted);
        groups.Verify(x => x.RemoveFromGroupAsync("conn-staff-1", SupportChatHub.StaffGroup, It.IsAny<CancellationToken>()), Times.Once);

        // Kiểm luôn ở tầng service: StaffSendAsync từ chối tài khoản không còn quyền nhân viên
        var svcRes = await service.StaffSendAsync(10, 20, "Thử gửi trực tiếp");
        Assert.False(svcRes.Success);
    }
}
