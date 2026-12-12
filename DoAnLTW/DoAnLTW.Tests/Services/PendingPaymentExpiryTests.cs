using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DoAnLTW.Tests.Services;

public class PendingPaymentExpiryTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 13, 3, 0, 0, TimeSpan.Zero); // 10:00 giờ Việt Nam

    private static IConfiguration Config(string? hold) => new ConfigurationBuilder()
        .AddInMemoryCollection(hold is null ? [] : new Dictionary<string, string?> { [PendingPayment.ConfigKey] = hold })
        .Build();

    private sealed class Env
    {
        public DbContext_TuiXach Db = TestDbContextFactory.Create();
        public MutableClock Clock = new(T0);
        public Mock<INotificationService> Notifications = new();
        public OrderService Orders(string? hold = null) => new(Db, new ProductPricingService(), Notifications.Object,
            Mock.Of<IOrderEmailQueue>(), NullLogger<OrderService>.Instance, Clock, Config(hold));
        public DateTime Now => VietnamTime.GetNow(Clock);

        public int AddProduct(int stock)
        {
            var p = new TuiXach { tenTui = "Túi", donGia = 500_000, soLuong = stock, maLoai = 1, maThuongHieu = 1 };
            Db.TuiXachs.Add(p);
            Db.SaveChanges();
            return p.maTui;
        }

        public int AddOrder(int maTui, int qty, string method = PaymentMethod.ChuyenKhoan, string pay = PaymentStatus.ChuaThanhToan,
            string status = OrderStatus.ChoDuyet, int ageMinutes = 0, string? note = null)
        {
            var o = new DonHang
            {
                maKH = 1, ngayDat = Now.AddMinutes(-ageMinutes), tongTien = 500_000L * qty, trangThai = status,
                trangThaiThanhToan = pay, phuongThucThanhToan = method, diaChiNhan = "HCM", tenNguoiNhan = "A",
                sdtNguoiNhan = "0901234567", ghiChu = note
            };
            o.ChiTietDonHangs.Add(new ChiTietDonHang { maTui = maTui, soLuong = qty, donGia = 500_000, thanhTien = 500_000L * qty });
            Db.DonHangs.Add(o);
            Db.SaveChanges();
            return o.maDH;
        }

        public DonHang Order(int id) { Db.ChangeTracker.Clear(); return Db.DonHangs.Single(x => x.maDH == id); }
        public int Stock(int id) { Db.ChangeTracker.Clear(); return Db.TuiXachs.Single(x => x.maTui == id).soLuong; }
    }

    [Fact]
    public async Task ExpiredTransferOrder_IsCancelled_StockRestored_NoteAppended_CustomerNotified()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 2);
        var id = env.AddOrder(tui, 3, ageMinutes: 31, note: "Giao giờ hành chính");

        var count = await env.Orders().ExpireUnpaidTransferOrdersAsync(env.Now);

        Assert.Equal(1, count);
        var order = env.Order(id);
        Assert.Equal(OrderStatus.DaHuy, order.trangThai);
        Assert.StartsWith("Giao giờ hành chính | ", order.ghiChu);
        Assert.Contains(OrderMessages.AutoCancelNote, order.ghiChu);
        Assert.Equal(5, env.Stock(tui));
        env.Notifications.Verify(n => n.NotifyOrderStatusChangedAsync(
            It.Is<OrderNotification>(o => o.MaDh == id && o.TrangThai == OrderStatus.DaHuy), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OrderWithinHoldWindow_IsKept()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 2);
        var id = env.AddOrder(tui, 1, ageMinutes: 29);

        Assert.Equal(0, await env.Orders().ExpireUnpaidTransferOrdersAsync(env.Now));
        Assert.Equal(OrderStatus.ChoDuyet, env.Order(id).trangThai);
        Assert.Equal(2, env.Stock(tui));
    }

    [Fact]
    public async Task AdvancingFakeClock_MakesOrderExpire()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 1);
        var id = env.AddOrder(tui, 1, ageMinutes: 0);
        var service = env.Orders();

        Assert.Equal(0, await service.ExpireUnpaidTransferOrdersAsync(VietnamTime.GetNow(env.Clock)));
        env.Clock.Advance(TimeSpan.FromMinutes(31));
        Assert.Equal(1, await service.ExpireUnpaidTransferOrdersAsync(VietnamTime.GetNow(env.Clock)));
        Assert.Equal(OrderStatus.DaHuy, env.Order(id).trangThai);
    }

    [Fact]
    public async Task ReportedPaidCodAndOtherStatusOrders_AreNeverCancelled()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 0);
        var reported = env.AddOrder(tui, 1, pay: PaymentStatus.ChoXacNhan, ageMinutes: 600);
        var paid = env.AddOrder(tui, 1, pay: PaymentStatus.DaThanhToan, ageMinutes: 600);
        var cod = env.AddOrder(tui, 1, method: PaymentMethod.COD, ageMinutes: 600);
        var shipping = env.AddOrder(tui, 1, status: OrderStatus.DangGiao, ageMinutes: 600);

        Assert.Equal(0, await env.Orders().ExpireUnpaidTransferOrdersAsync(env.Now));
        Assert.All(new[] { reported, paid, cod, shipping }, id => Assert.NotEqual(OrderStatus.DaHuy, env.Order(id).trangThai));
        Assert.Equal(0, env.Stock(tui));
    }

    [Fact]
    public async Task RunningTwice_RestoresStockOnlyOnce()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 0);
        env.AddOrder(tui, 2, ageMinutes: 45);
        var service = env.Orders();

        Assert.Equal(1, await service.ExpireUnpaidTransferOrdersAsync(env.Now));
        Assert.Equal(0, await service.ExpireUnpaidTransferOrdersAsync(env.Now));
        Assert.Equal(2, env.Stock(tui));
        env.Notifications.Verify(n => n.NotifyOrderStatusChangedAsync(It.IsAny<OrderNotification>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("10", true)]
    public async Task HoldMinutesConfig_ZeroDisables_CustomValueApplies(string hold, bool expectsCancel)
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 0);
        var id = env.AddOrder(tui, 1, ageMinutes: 15);

        await env.Orders(hold).ExpireUnpaidTransferOrdersAsync(env.Now);
        Assert.Equal(expectsCancel, env.Order(id).trangThai == OrderStatus.DaHuy);
    }

    [Theory]
    [InlineData(null, 30)]
    [InlineData("", 30)]
    [InlineData("abc", 30)]
    [InlineData("-5", 0)]
    [InlineData("45", 45)]
    public void GetHoldMinutes_DefaultsTo30AndClamps(string? raw, int expected) =>
        Assert.Equal(expected, PendingPayment.GetHoldMinutes(Config(raw)));

    [Fact]
    public async Task LongCustomerNote_StillFitsColumnAfterSystemNote()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 0);
        var id = env.AddOrder(tui, 1, ageMinutes: 40, note: new string('x', 500));
        await env.Orders().ExpireUnpaidTransferOrdersAsync(env.Now);
        var note = env.Order(id).ghiChu!;
        Assert.True(note.Length <= 500);
        Assert.Contains(OrderMessages.AutoCancelNote, note);
    }

    [Fact]
    public async Task CustomerReportingTransferOnAutoCancelledOrder_GetsFriendlyMessage()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 0);
        var id = env.AddOrder(tui, 1, ageMinutes: 40);
        var service = env.Orders();
        await service.ExpireUnpaidTransferOrdersAsync(env.Now);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ConfirmTransferredAsync(1, id));
        Assert.Contains("quá hạn giữ hàng", ex.Message);
        Assert.Contains("liên hệ shop", ex.Message);
    }

    [Fact]
    public async Task AdminConfirmingPaymentOfAutoCancelledOrder_IsRejectedWithClearMessage()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 0);
        var id = env.AddOrder(tui, 1, ageMinutes: 40);
        await env.Orders().ExpireUnpaidTransferOrdersAsync(env.Now);

        var result = await new AdminOrderService(env.Db, env.Notifications.Object, env.Clock).ConfirmPaymentAsync(id);
        Assert.False(result.Success);
        Assert.Contains("quá hạn", result.Error);
        Assert.NotEqual(PaymentStatus.DaThanhToan, env.Order(id).trangThaiThanhToan);
    }

    [Fact]
    public async Task GetPayment_ReturnsHoldDeadline_AndHistoryMapsIt()
    {
        var env = new Env();
        var tui = env.AddProduct(stock: 1);
        var id = env.AddOrder(tui, 1, ageMinutes: 5);
        var service = env.Orders();

        var payment = await service.GetPaymentAsync(1, id);
        Assert.Equal(env.Now.AddMinutes(-5).AddMinutes(30), payment!.GiuHangDen);
        var history = await service.GetHistoryAsync(1);
        Assert.Equal(payment.GiuHangDen, history.Single().GiuHangDen);
    }

    [Theory]
    [InlineData(null, "30 phút")]
    [InlineData("15", "15 phút")]
    [InlineData("0", "không tự hủy")]
    public async Task ChatbotPaymentAnswer_UsesSameConfigAsOrders(string? hold, string expected)
    {
        var db = TestDbContextFactory.Create();
        var customer = new Mock<ICurrentCustomerService>();
        customer.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var chat = new DoAnLTW.Services.Chatbot.ChatBusinessService(db, customer.Object, Mock.Of<IOrderService>(),
            NullLogger<DoAnLTW.Services.Chatbot.ChatBusinessService>.Instance, null, Config(hold));

        var answer = await chat.AnswerAsync(new DoAnLTW.Services.Chatbot.BusinessRoute("payment"));
        Assert.Contains(expected, answer.Reply);
    }

    [Fact]
    public async Task Sweeper_SwallowsErrors_AndKeepsHostAlive()
    {
        var services = new ServiceCollection();
        var failing = new Mock<IOrderService>();
        failing.Setup(x => x.ExpireUnpaidTransferOrdersAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db down"));
        services.AddSingleton(failing.Object);
        using var provider = services.BuildServiceProvider();
        var sweeper = new PendingPaymentExpiryService(provider.GetRequiredService<IServiceScopeFactory>(), TimeProvider.System,
            Config(null), NullLogger<PendingPaymentExpiryService>.Instance);

        Assert.Equal(0, await sweeper.SweepOnceAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Sweeper_CallsServiceWithVietnamTime()
    {
        var clock = new MutableClock(T0);
        var orders = new Mock<IOrderService>();
        orders.Setup(x => x.ExpireUnpaidTransferOrdersAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(2);
        var provider = new ServiceCollection().AddSingleton(orders.Object).BuildServiceProvider();
        var sweeper = new PendingPaymentExpiryService(provider.GetRequiredService<IServiceScopeFactory>(), clock, Config(null),
            NullLogger<PendingPaymentExpiryService>.Instance);

        Assert.Equal(2, await sweeper.SweepOnceAsync(CancellationToken.None));
        orders.Verify(x => x.ExpireUnpaidTransferOrdersAsync(new DateTime(2026, 12, 13, 10, 0, 0), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ---- giao diện: dòng "Giữ hàng đến" và lý do hủy ----

    private sealed class HeaderAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("X-Test-Role")) return Task.FromResult(AuthenticateResult.NoResult());
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Name, "khach1"),
                new Claim(ClaimTypes.Role, Roles.Customer)
            };
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name)), Scheme.Name)));
        }
    }

    private static WebApplicationFactory<Program> Factory(string dbName) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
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
                services.AddAuthentication(o => { o.DefaultAuthenticateScheme = "Test"; o.DefaultChallengeScheme = "Test"; })
                    .AddScheme<AuthenticationSchemeOptions, HeaderAuthHandler>("Test", _ => { });
            });
        });

    [Fact]
    public async Task PaymentAndHistoryPages_ShowHoldDeadline_AndCancelledOrderShowsReason()
    {
        using var factory = Factory(Guid.NewGuid().ToString());
        int pending, expired;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            db.Database.EnsureCreated();
            db.TaiKhoans.Add(new TaiKhoan { maTK = 1, tenDangNhap = "khach1", matKhau = "x", vaiTro = Roles.Customer });
            db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách" });
            db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "B" });
            db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "T" });
            db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi A", maLoai = 1, maThuongHieu = 1, donGia = 500000, soLuong = 3 });
            db.SaveChanges();
            DonHang Make(string status, string? note) => new()
            {
                maKH = 1, ngayDat = VietnamTime.Now, tongTien = 500000, trangThai = status, diaChiNhan = "HCM",
                tenNguoiNhan = "A", sdtNguoiNhan = "0901234567", phuongThucThanhToan = PaymentMethod.ChuyenKhoan,
                trangThaiThanhToan = PaymentStatus.ChuaThanhToan, ghiChu = note,
                ChiTietDonHangs = { new ChiTietDonHang { maTui = 1, soLuong = 1, donGia = 500000, thanhTien = 500000 } }
            };
            var a = Make(OrderStatus.ChoDuyet, null);
            var b = Make(OrderStatus.DaHuy, "[Hệ thống] " + OrderMessages.AutoCancelNote + ".");
            db.DonHangs.AddRange(a, b);
            db.SaveChanges();
            pending = a.maDH; expired = b.maDH;
        }
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        async Task<string> Get(string path)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, path);
            req.Headers.Add("X-Test-Role", Roles.Customer);
            using var res = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            return WebUtility.HtmlDecode(await res.Content.ReadAsStringAsync());
        }

        var payment = await Get($"/Orders/Payment/{pending}");
        Assert.Contains("Giữ hàng đến", payment);
        Assert.Contains("data-hold-until", payment);
        Assert.Contains("role=\"timer\"", payment);
        Assert.Contains("data-hold-expired role=\"alert\"", payment);
        var history = await Get("/Orders/History");
        Assert.Contains("Giữ hàng đến", history);
        Assert.Contains("role=\"timer\"", history);
        Assert.Contains("Lý do: tự hủy do quá hạn thanh toán chuyển khoản", history);
        Assert.Equal(2, new[] { pending, expired }.Length);
    }
}
