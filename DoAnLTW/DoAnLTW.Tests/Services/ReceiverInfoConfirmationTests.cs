using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Constants;
using DoAnLTW.Controllers;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DoAnLTW.Tests.Services;

/// <summary>Khóa xác nhận thông tin nhận hàng: khách xác nhận thì nhân viên mới được duyệt, hủy không bị chặn.</summary>
public class ReceiverInfoConfirmationTests
{
    private static OrderService Orders(DbContext_TuiXach db) =>
        new(db, new ProductPricingService(), new Mock<INotificationService>().Object, Mock.Of<IOrderEmailQueue>(), NullLogger<OrderService>.Instance);

    private static DonHang Order(int id, int maKh = 8, string status = OrderStatus.ChoDuyet, DateTime? confirmed = null) => new()
    {
        maDH = id, maKH = maKh, trangThai = status, XacNhanThongTinLuc = confirmed,
        tenNguoiNhan = "Cũ", sdtNguoiNhan = "0900000001", diaChiNhan = "Địa chỉ cũ",
        tongTien = 500_000, khuVucGiao = "Miền Nam", phuongThucThanhToan = PaymentMethod.COD
    };

    [Theory]
    [InlineData(OrderStatus.DangGiao)]
    [InlineData(OrderStatus.HoanTat)]
    [InlineData(OrderStatus.DaHuy)]
    public async Task Confirm_IsRejected_WhenOrderIsNotPending(string status)
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1, status: status));
        await db.SaveChangesAsync();

        var result = await Orders(db).ConfirmReceiverInfoAsync(8, 1, "Mới", "0900000002", "Địa chỉ mới");

        Assert.False(result.Success);
        Assert.Contains("Chờ duyệt", result.Error);
        var saved = db.DonHangs.Single();
        Assert.Null(saved.XacNhanThongTinLuc);
        Assert.Equal("Địa chỉ cũ", saved.diaChiNhan);
        Assert.Empty(db.DonHangLichSus);
    }

    [Fact]
    public async Task Confirm_ByAnotherCustomer_LooksLikeNotFound_AndChangesNothing()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1));
        await db.SaveChangesAsync();

        var result = await Orders(db).ConfirmReceiverInfoAsync(9, 1, "Kẻ lạ", "0900000009", "Nơi khác");

        Assert.Equal("Không tìm thấy đơn hàng.", result.Error);
        var saved = db.DonHangs.Single();
        Assert.Null(saved.XacNhanThongTinLuc);
        Assert.Equal("Cũ", saved.tenNguoiNhan);
        Assert.Empty(db.DonHangLichSus);
    }

    [Theory]
    [InlineData("", "0900000002", "Địa chỉ")]
    [InlineData("   ", "0900000002", "Địa chỉ")]
    [InlineData("Tên", "12345", "Địa chỉ")]
    [InlineData("Tên", "abcdefghij", "Địa chỉ")]
    [InlineData("Tên", "0900000002", "")]
    [InlineData("Tên", "0900000002", "   ")]
    [InlineData(null, null, null)]
    public async Task Confirm_WithInvalidInput_FailsAndKeepsLockOpen(string? name, string? phone, string? address)
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1));
        await db.SaveChangesAsync();

        var result = await Orders(db).ConfirmReceiverInfoAsync(8, 1, name, phone, address);

        Assert.False(result.Success);
        var saved = db.DonHangs.Single();
        Assert.Null(saved.XacNhanThongTinLuc);
        Assert.Equal("Cũ", saved.tenNguoiNhan);
        Assert.Equal("0900000001", saved.sdtNguoiNhan);
        Assert.Equal("Địa chỉ cũ", saved.diaChiNhan);
        Assert.Empty(db.DonHangLichSus);
    }

    [Fact]
    public async Task Confirm_TooLongValues_AreRejectedByCheckoutRules()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1));
        await db.SaveChangesAsync();
        var service = Orders(db);

        Assert.False((await service.ConfirmReceiverInfoAsync(8, 1, new string('a', 101), "0900000002", "x")).Success);
        Assert.False((await service.ConfirmReceiverInfoAsync(8, 1, "a", "0900000002", new string('b', 256))).Success);
        Assert.Null(db.DonHangs.Single().XacNhanThongTinLuc);
    }

    [Fact]
    public async Task Confirm_SavesThreeFields_SetsClock_AddsOneTimelineRow_AndSecondConfirmDoesNotOverwrite()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1));
        await db.SaveChangesAsync();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 20, 3, 0, 0, TimeSpan.Zero));
        var service = new OrderService(db, new ProductPricingService(), new Mock<INotificationService>().Object,
            Mock.Of<IOrderEmailQueue>(), NullLogger<OrderService>.Instance, clock);

        var first = await service.ConfirmReceiverInfoAsync(8, 1, "  Tên mới  ", "0900000002", "  12 Lê Lợi  ");
        Assert.True(first.Success);
        db.ChangeTracker.Clear();
        var saved = db.DonHangs.Single();
        Assert.Equal(new DateTime(2026, 12, 20, 10, 0, 0), saved.XacNhanThongTinLuc);
        Assert.Equal("Tên mới", saved.tenNguoiNhan);
        Assert.Equal("0900000002", saved.sdtNguoiNhan);
        Assert.Equal("12 Lê Lợi", saved.diaChiNhan);
        Assert.Equal(500_000, saved.tongTien);
        Assert.Equal("Miền Nam", saved.khuVucGiao);
        Assert.Equal(PaymentMethod.COD, saved.phuongThucThanhToan);
        var row = Assert.Single(db.DonHangLichSus);
        Assert.Equal(OrderTimelineEvent.XacNhanThongTin, row.Loai);
        Assert.Equal("Khách hàng", row.NguonThucHien);

        clock.Advance(TimeSpan.FromHours(1));
        var second = await service.ConfirmReceiverInfoAsync(8, 1, "Khác", "0900000003", "Nơi khác");
        Assert.False(second.Success);
        Assert.Contains("đã được xác nhận", second.Error);
        db.ChangeTracker.Clear();
        Assert.Equal(new DateTime(2026, 12, 20, 10, 0, 0), db.DonHangs.Single().XacNhanThongTinLuc);
        Assert.Equal("12 Lê Lợi", db.DonHangs.Single().diaChiNhan);
        Assert.Single(db.DonHangLichSus);
    }

    [Theory]
    [InlineData(OrderStatus.DangGiao)]
    [InlineData(OrderStatus.HoanTat)]
    public async Task Admin_CannotApprove_WhenCustomerHasNotConfirmed(string target)
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1));
        await db.SaveChangesAsync();
        var admin = new AdminOrderService(db, new Mock<INotificationService>().Object);

        var result = await admin.UpdateStatusAsync(1, target);

        Assert.False(result.Success);
        Assert.Equal("Khách hàng chưa xác nhận thông tin nhận hàng nên chưa thể duyệt đơn.", result.Error);
        db.ChangeTracker.Clear();
        Assert.Equal(OrderStatus.ChoDuyet, db.DonHangs.Single().trangThai);
    }

    [Fact]
    public async Task Admin_CanApprove_AfterConfirmation_AndCancelIsNeverBlocked()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1, confirmed: DateTime.Now));
        db.DonHangs.Add(Order(2));
        await db.SaveChangesAsync();
        var admin = new AdminOrderService(db, new Mock<INotificationService>().Object);

        Assert.True((await admin.UpdateStatusAsync(1, OrderStatus.DangGiao)).Success);
        Assert.True((await admin.UpdateStatusAsync(1, OrderStatus.HoanTat)).Success);
        Assert.True((await admin.UpdateStatusAsync(2, OrderStatus.DaHuy)).Success);
        db.ChangeTracker.Clear();
        Assert.Equal(OrderStatus.HoanTat, db.DonHangs.Single(x => x.maDH == 1).trangThai);
        Assert.Equal(OrderStatus.DaHuy, db.DonHangs.Single(x => x.maDH == 2).trangThai);
    }

    [Fact]
    public async Task Admin_ExistingRules_AreUnchanged_ForConfirmedOrders()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(Order(1, confirmed: DateTime.Now));
        db.DonHangs.Add(Order(2, status: OrderStatus.HoanTat, confirmed: DateTime.Now));
        var transfer = Order(3, confirmed: DateTime.Now);
        transfer.phuongThucThanhToan = PaymentMethod.ChuyenKhoan;
        transfer.trangThaiThanhToan = PaymentStatus.ChuaThanhToan;
        db.DonHangs.Add(transfer);
        await db.SaveChangesAsync();
        var admin = new AdminOrderService(db, new Mock<INotificationService>().Object);

        Assert.False((await admin.UpdateStatusAsync(1, OrderStatus.ChoDuyet)).Success);
        Assert.False((await admin.UpdateStatusAsync(2, OrderStatus.DangGiao)).Success);
        Assert.False((await admin.UpdateStatusAsync(3, OrderStatus.DangGiao)).Success);
    }

    [Theory]
    [InlineData(PaymentMethod.COD)]
    [InlineData(PaymentMethod.ChuyenKhoan)]
    public async Task Checkout_AlwaysRedirectsToConfirmInfo(string method)
    {
        var orders = new Mock<IOrderService>();
        orders.Setup(x => x.CheckoutAsync(8, It.IsAny<CheckoutViewModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrderViewModel(42, DateTime.Now, OrderStatus.ChoDuyet, "x", 1000, [],
                PhuongThucThanhToan: method));
        var customer = new Mock<ICurrentCustomerService>();
        customer.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(8);
        var controller = new OrdersController(Mock.Of<ICartService>(), orders.Object, customer.Object);
        LegacyTestHelpers.SetupMockControllerContext(controller);

        var result = await controller.Checkout(new CheckoutViewModel { PhuongThucThanhToan = method }, CancellationToken.None);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(OrdersController.ConfirmInfo), redirect.ActionName);
        Assert.Equal(42, redirect.RouteValues!["id"]);
    }

    [Fact]
    public void ConfirmInfoPost_RequiresAntiforgery_AndUsesOnlyThreeFormFields()
    {
        var post = typeof(OrdersController).GetMethods()
            .Single(m => m.Name == nameof(OrdersController.ConfirmInfo) && m.GetCustomAttributes(typeof(HttpPostAttribute), true).Length > 0);
        Assert.NotEmpty(post.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true));
        Assert.Equal(["id", "tenNguoiNhan", "sdtNguoiNhan", "diaChiNhan", "ct"], post.GetParameters().Select(p => p.Name).ToArray());
    }

    // ---------- HTTP / Razor ----------

    private sealed class HeaderAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Role", out var role) || string.IsNullOrWhiteSpace(role))
                return Task.FromResult(AuthenticateResult.NoResult());
            var id = Request.Headers.TryGetValue("X-Test-AccountId", out var v) ? v.ToString() : "1";
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, id),
                new Claim(ClaimTypes.Name, "u" + id),
                new Claim(ClaimTypes.Role, role.ToString())
            };
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name)), Scheme.Name)));
        }
    }

    private static WebApplicationFactory<Program> Factory()
    {
        var dbName = Guid.NewGuid().ToString();
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName).ReplaceService<Microsoft.EntityFrameworkCore.Storage.IDbContextTransactionManager, FakeInMemoryTransactionManager>());
                foreach (var s in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList())
                    services.Remove(s);
                services.AddAuthentication(o => { o.DefaultAuthenticateScheme = "Test"; o.DefaultChallengeScheme = "Test"; })
                    .AddScheme<AuthenticationSchemeOptions, HeaderAuthHandler>("Test", _ => { });
            });
        });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        db.Database.EnsureCreated();
        db.TaiKhoans.AddRange(
            new TaiKhoan { maTK = 1, tenDangNhap = "khach1", matKhau = "x", vaiTro = Roles.Customer },
            new TaiKhoan { maTK = 2, tenDangNhap = "khach2", matKhau = "x", vaiTro = Roles.Customer });
        db.KhachHangs.AddRange(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách Một" }, new KhachHang { maKH = 2, maTK = 2, hoTen = "Khách Hai" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Basau" });
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Tote" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi Tote Kem", maLoai = 1, maThuongHieu = 1, donGia = 500_000, soLuong = 5 });
        db.DonHangs.AddRange(
            WithItem(Order(1, maKh: 1)),
            WithItem(Order(2, maKh: 1, confirmed: new DateTime(2026, 12, 20, 9, 30, 0))),
            WithItem(Order(3, maKh: 1, status: OrderStatus.DangGiao, confirmed: new DateTime(2026, 12, 20, 9, 30, 0))));
        db.SaveChanges();
        return factory;
    }

    private static DonHang WithItem(DonHang order)
    {
        order.ChiTietDonHangs = [new ChiTietDonHang { maTui = 1, soLuong = 1, donGia = 500_000, thanhTien = 500_000 }];
        return order;
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, int? account = 1, string role = Roles.Customer)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
        if (account is int id)
        {
            request.Headers.Add("X-Test-Role", role);
            request.Headers.Add("X-Test-AccountId", id.ToString());
        }
        return request;
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    private static async Task<string> BodyAsync(HttpClient client, string url, int? account = 1, string role = Roles.Customer)
    {
        using var request = Request(HttpMethod.Get, url, account, role);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Http_Owner_Sees_Editable_Page_Without_Timer_Wording()
    {
        using var factory = Factory();
        using var client = Client(factory);

        var html = await BodyAsync(client, "/Orders/ConfirmInfo/1");

        Assert.Contains("Vui lòng kiểm tra tên, số điện thoại và địa chỉ nhận hàng. Cửa hàng chỉ duyệt đơn sau khi bạn xác nhận.", Regex.Replace(Regex.Replace(html, "<[^>]+>", ""), "\\s+", " "));
        Assert.Contains("name=\"tenNguoiNhan\"", html);
        Assert.Contains("name=\"sdtNguoiNhan\"", html);
        Assert.Contains("name=\"diaChiNhan\"", html);
        Assert.Contains("Xác nhận thông tin nhận hàng</button>", html);
        Assert.DoesNotContain("khuVuc", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("30 phút", html);
        Assert.DoesNotContain("tự động xác nhận", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hẹn giờ", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Túi Tote Kem", html);
    }

    [Fact]
    public async Task Http_Confirmed_Or_NotPending_Order_Is_ReadOnly_WithoutInputs()
    {
        using var factory = Factory();
        using var client = Client(factory);

        var confirmed = await BodyAsync(client, "/Orders/ConfirmInfo/2");
        Assert.Contains("Đã xác nhận lúc 09:30 20/12/2026", confirmed);
        Assert.DoesNotContain("name=\"tenNguoiNhan\"", confirmed);
        Assert.DoesNotContain("name=\"diaChiNhan\"", confirmed);
        Assert.DoesNotContain("Xác nhận thông tin nhận hàng</button>", confirmed);
        Assert.DoesNotContain("<form", confirmed.Split("<main", 2)[1].Split("</main>")[0]);

        var shipping = await BodyAsync(client, "/Orders/ConfirmInfo/3");
        Assert.DoesNotContain("Xác nhận thông tin nhận hàng</button>", shipping);
        Assert.DoesNotContain("name=\"sdtNguoiNhan\"", shipping);
    }

    [Fact]
    public async Task Http_AnotherCustomer_Gets404()
    {
        using var factory = Factory();
        using var client = Client(factory);

        using var other = await client.SendAsync(Request(HttpMethod.Get, "/Orders/ConfirmInfo/1", account: 2));
        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);

    }

    [Fact]
    public async Task Http_Anonymous_IsSentToLogin_ForGetAndPost()
    {
        var dbName = Guid.NewGuid().ToString();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
                foreach (var s in services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList())
                    services.Remove(s);
            });
        });
        using var client = Client(factory);
        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Post })
        {
            using var response = await client.SendAsync(Request(method, "/Orders/ConfirmInfo/1", account: null));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/Account/Login", response.Headers.Location?.AbsolutePath);
        }
    }

    [Fact]
    public async Task Http_Post_WithoutAntiforgery_IsRejected_And_WithToken_RedirectsToHistory()
    {
        using var factory = Factory();
        using var client = Client(factory);

        using var noToken = Request(HttpMethod.Post, "/Orders/ConfirmInfo/1");
        noToken.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        { ["tenNguoiNhan"] = "A", ["sdtNguoiNhan"] = "0900000002", ["diaChiNhan"] = "B" });
        using var rejected = await client.SendAsync(noToken);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        var page = await BodyAsync(client, "/Orders/ConfirmInfo/1");
        var token = Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token));

        using var bad = Request(HttpMethod.Post, "/Orders/ConfirmInfo/1");
        bad.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        { ["__RequestVerificationToken"] = token, ["tenNguoiNhan"] = "A", ["sdtNguoiNhan"] = "sai", ["diaChiNhan"] = "B" });
        using var invalid = await client.SendAsync(bad);
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        Assert.Contains("alert alert-danger", await invalid.Content.ReadAsStringAsync());

        using var ok = Request(HttpMethod.Post, "/Orders/ConfirmInfo/1");
        ok.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        { ["__RequestVerificationToken"] = token, ["tenNguoiNhan"] = "Tên Mới", ["sdtNguoiNhan"] = "0900000002", ["diaChiNhan"] = "Số 1 Lê Lợi" });
        using var accepted = await client.SendAsync(ok);
        var acceptedBody = await accepted.Content.ReadAsStringAsync();
        Assert.True(accepted.StatusCode == HttpStatusCode.Redirect, acceptedBody.Contains("alert-danger") ? acceptedBody.Substring(acceptedBody.IndexOf("alert-danger"), 220) : "no danger alert: " + accepted.StatusCode);
        Assert.Equal("/Orders/History", accepted.Headers.Location?.OriginalString);

        using var scope = factory.Services.CreateScope();
        var saved = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>().DonHangs.Single(x => x.maDH == 1);
        Assert.NotNull(saved.XacNhanThongTinLuc);
        Assert.Equal("Số 1 Lê Lợi", saved.diaChiNhan);
    }

    [Fact]
    public async Task Http_History_ShowsNeedConfirmLabelAndLink_OnlyForUnconfirmedPending()
    {
        using var factory = Factory();
        using var client = Client(factory);

        var html = await BodyAsync(client, "/Orders/History");

        Assert.Contains("Cần xác nhận thông tin nhận hàng", html);
        Assert.Contains("href=\"/Orders/ConfirmInfo/1\"", html);
        Assert.DoesNotContain("href=\"/Orders/ConfirmInfo/2\"", html);
        Assert.DoesNotContain("href=\"/Orders/ConfirmInfo/3\"", html);
        Assert.Contains("Đã bàn giao đơn vị vận chuyển", html);
    }

    [Fact]
    public async Task Http_Admin_Detail_And_List_Reflect_Lock()
    {
        using var factory = Factory();
        using var client = Client(factory);

        var pending = await BodyAsync(client, "/Admin/AdminOrder/Detail/1", account: 99, role: Roles.Admin);
        Assert.Contains("Chờ khách xác nhận thông tin nhận hàng", pending);
        Assert.Contains("Khách hàng chưa xác nhận thông tin nhận hàng", pending);
        Assert.Contains("-- Chọn trạng thái --", pending);
        Assert.Matches("<option value=\"Đang giao\"[^>]*disabled", pending);
        Assert.DoesNotMatch("<option value=\"Đã hủy\"[^>]*disabled", pending);

        var confirmed = await BodyAsync(client, "/Admin/AdminOrder/Detail/2", account: 99, role: Roles.Admin);
        Assert.Contains("Đã xác nhận thông tin nhận hàng", confirmed);
        Assert.DoesNotContain("-- Chọn trạng thái --", confirmed);
        Assert.Contains("09:30", confirmed);
        Assert.DoesNotMatch("<option value=\"Đang giao\"[^>]*disabled", confirmed);

        var list = await BodyAsync(client, "/Admin/AdminOrder", account: 99, role: Roles.Admin);
        Assert.Contains("Chờ khách xác nhận thông tin nhận hàng", list);
        Assert.Contains("Đã xác nhận thông tin nhận hàng", list);
    }

    // ---------- Đua trên SQL Server thật ----------

    [SqlServerFact]
    public async Task Race_ConfirmVsApprove_NeverLeavesApprovedOrderWithoutConfirmation()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var approvedAfterConfirm = 0;
        var rejectedBeforeConfirm = 0;
        for (var round = 0; round < 15; round++)
        {
            var product = await env.AddProductAsync(stock: 5);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product);
            var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;
            Assert.Null((await env.OrderAsync(order.MaDonHang)).XacNhanThongTinLuc);

            var results = await SqlServerRaceDb.RaceAsync(
                async () => { await using var ctx = env.NewContext(); return ("confirm", await env.Orders(ctx).ConfirmReceiverInfoAsync(customer, order.MaDonHang, "Tên", "0900000002", "Địa chỉ")); },
                async () => { await using var ctx = env.NewContext(); return ("approve", await env.AdminOrders(ctx).UpdateStatusAsync(order.MaDonHang, OrderStatus.DangGiao)); });

            var confirm = results.Single(r => r.Item1 == "confirm").Item2;
            var approve = results.Single(r => r.Item1 == "approve").Item2;
            var final = await env.OrderAsync(order.MaDonHang);

            Assert.True(confirm.Success, confirm.Error);
            Assert.NotNull(final.XacNhanThongTinLuc);
            if (approve.Success)
            {
                Assert.Equal(OrderStatus.DangGiao, final.trangThai);
                approvedAfterConfirm++;
            }
            else
            {
                Assert.Equal(OrderStatus.ChoDuyet, final.trangThai);
                rejectedBeforeConfirm++;
            }
            // Dù kết quả đua thế nào cũng không có đơn đã duyệt mà chưa xác nhận.
            Assert.False(final.trangThai != OrderStatus.ChoDuyet && final.XacNhanThongTinLuc == null);
        }
        Assert.Equal(15, approvedAfterConfirm + rejectedBeforeConfirm);
    }

    [SqlServerFact]
    public async Task Race_TwoConfirmations_OnlyOneWins_AndCancelStillRestoresStock()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 3);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product);
        var order = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order!;
        Assert.Equal(2, await env.StockAsync(product));

        var results = await SqlServerRaceDb.RaceAsync(
            async () => { await using var ctx = env.NewContext(); return await env.Orders(ctx).ConfirmReceiverInfoAsync(customer, order.MaDonHang, "A", "0900000002", "Một"); },
            async () => { await using var ctx = env.NewContext(); return await env.Orders(ctx).ConfirmReceiverInfoAsync(customer, order.MaDonHang, "B", "0900000003", "Hai"); });
        Assert.Single(results, r => r.Success);
        await using (var ctx = env.NewContext())
            Assert.Equal(1, await ctx.DonHangLichSus.CountAsync(x => x.MaDH == order.MaDonHang && x.Loai == OrderTimelineEvent.XacNhanThongTin));

        var order2Product = await env.AddProductAsync(stock: 3);
        await env.AddToCartAsync(customer, order2Product);
        var unconfirmed = (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([order2Product]))).Order!;
        await using (var ctx = env.NewContext())
            Assert.True((await env.AdminOrders(ctx).UpdateStatusAsync(unconfirmed.MaDonHang, OrderStatus.DaHuy)).Success);
        Assert.Equal(3, await env.StockAsync(order2Product));
    }
}
