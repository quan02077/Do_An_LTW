using System.Text.Json;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class BankWebhookTests
{
    private const string TestSecret = "test-webhook-secret-key-2026";
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 13, 12, 0, 0, TimeSpan.FromHours(7));

    private static IConfiguration BuildConfig(string? secret = TestSecret) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [BankWebhookService.SecretConfigKey] = secret
        }).Build();

    private static (BankWebhookService Service, DoAnLTW.Data.DbContext_TuiXach Db, DonHang Order) CreateScenario(
        decimal amount = 500000m,
        string orderStatus = OrderStatus.ChoDuyet,
        string payMethod = PaymentMethod.ChuyenKhoan,
        string payStatus = PaymentStatus.ChuaThanhToan)
    {
        var db = TestDbContextFactory.Create();
        var tk = new TaiKhoan { tenDangNhap = "wh_user", matKhau = "x", vaiTro = Roles.Customer };
        db.TaiKhoans.Add(tk);
        db.SaveChanges();
        var kh = new KhachHang { maTK = tk.maTK, hoTen = "Khách Webhook", sdt = "0901234567" };
        db.KhachHangs.Add(kh);
        db.SaveChanges();

        var order = new DonHang
        {
            maKH = kh.maKH,
            ngayDat = FixedNow.DateTime,
            tongTien = amount,
            trangThai = orderStatus,
            diaChiNhan = "Q.1, TP.HCM",
            tenNguoiNhan = "Khách Webhook",
            sdtNguoiNhan = "0901234567",
            phuongThucThanhToan = payMethod,
            trangThaiThanhToan = payStatus
        };
        db.DonHangs.Add(order);
        db.SaveChanges();

        var svc = new BankWebhookService(db, new Mock<INotificationService>().Object, BuildConfig(), NullLogger<BankWebhookService>.Instance, new MutableClock(FixedNow));
        return (svc, db, order);
    }

    private static (string Body, string Ts, string Sig) Sign(object payload, long? tsOverride = null, string secret = TestSecret)
    {
        var body = JsonSerializer.Serialize(payload);
        var ts = tsOverride ?? FixedNow.ToUnixTimeSeconds();
        var sig = BankWebhookService.ComputeSignature(secret, ts, body);
        return (body, ts.ToString(), sig);
    }

    [Fact]
    public async Task ValidSignedWebhook_MatchesOrderAndMarksPaid()
    {
        var (svc, db, order) = CreateScenario(amount: 650000m);
        using var _ = db;

        var (body, ts, sig) = Sign(new { transactionId = "TX-001", amount = 650000m, description = $"Chuyen khoan BASAU {order.MaHienThi}" });
        var res = await svc.ProcessSignedAsync(body, ts, sig);

        Assert.Equal(200, res.StatusCode);
        Assert.Equal("matched", res.Outcome);
        Assert.Equal(order.maDH, res.MatchedOrderId);

        var reloaded = await db.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.maDH);
        Assert.Equal(PaymentStatus.DaThanhToan, reloaded.trangThaiThanhToan);
        Assert.NotNull(reloaded.ngayThanhToan);
        Assert.False(reloaded.canHoanTien);
    }

    [Fact]
    public async Task InvalidSignature_Returns401_AndDoesNotTouchOrder()
    {
        var (svc, db, order) = CreateScenario();
        using var _ = db;

        var (body, ts, _) = Sign(new { transactionId = "TX-BAD", amount = 500000m, description = $"BASAU {order.MaHienThi}" });
        var res = await svc.ProcessSignedAsync(body, ts, "deadbeef");

        Assert.Equal(401, res.StatusCode);
        Assert.Equal("invalid_signature", res.Outcome);
        Assert.Equal(PaymentStatus.ChuaThanhToan, (await db.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.maDH)).trangThaiThanhToan);
        Assert.Empty(await db.GiaoDichNganHangs.ToListAsync());
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("1000.001")]
    [InlineData("500000.005")]
    [InlineData("1000000000001")]
    [InlineData("99999999999999999999")]
    public async Task SignedAmountOutsideColumnRange_Returns400_InsteadOfDatabaseError(string amount)
    {
        var (svc, db, order) = CreateScenario();
        using var _ = db;

        var raw = "{\"transactionId\":\"TX-RANGE\",\"amount\":" + amount + ",\"description\":\"BASAU " + order.MaHienThi + "\"}";
        var ts = FixedNow.ToUnixTimeSeconds();
        var res = await svc.ProcessSignedAsync(raw, ts.ToString(), BankWebhookService.ComputeSignature(TestSecret, ts, raw));

        Assert.Equal(400, res.StatusCode);
        Assert.Equal("invalid_payload", res.Outcome);
        Assert.Empty(await db.GiaoDichNganHangs.ToListAsync());
    }

    [Theory]
    [InlineData(-301)]
    [InlineData(301)]
    public async Task ReplayTimestampOutside5Minutes_Returns401(long offsetSeconds)
    {
        var (svc, db, order) = CreateScenario();
        using var _ = db;

        var badTs = FixedNow.ToUnixTimeSeconds() + offsetSeconds;
        var (body, ts, sig) = Sign(new { transactionId = "TX-OLD", amount = 500000m, description = $"BASAU {order.MaHienThi}" }, tsOverride: badTs);
        var res = await svc.ProcessSignedAsync(body, ts, sig);

        Assert.Equal(401, res.StatusCode);
        Assert.Equal("replay_rejected", res.Outcome);
    }

    [Fact]
    public async Task DuplicateTransactionId_IsIdempotent()
    {
        var (svc, db, order) = CreateScenario();
        using var _ = db;

        var (body, ts, sig) = Sign(new { transactionId = "TX-DUP-1", amount = 500000m, description = $"BASAU {order.MaHienThi}" });
        var first = await svc.ProcessSignedAsync(body, ts, sig);
        var second = await svc.ProcessSignedAsync(body, ts, sig);

        Assert.Equal("matched", first.Outcome);
        Assert.Equal("duplicate", second.Outcome);
        Assert.Equal(1, await db.GiaoDichNganHangs.CountAsync(x => x.MaGiaoDich == "TX-DUP-1"));
    }

    [Fact]
    public async Task CancelledOrderReceivingTransfer_FlagsCanHoanTien()
    {
        var (svc, db, order) = CreateScenario(orderStatus: OrderStatus.DaHuy);
        using var _ = db;

        var (body, ts, sig) = Sign(new { transactionId = "TX-CANCELLED", amount = 500000m, description = $"BASAU {order.MaHienThi}" });
        var res = await svc.ProcessSignedAsync(body, ts, sig);

        Assert.Equal(200, res.StatusCode);
        Assert.Equal("refund_required", res.Outcome);
        var reloaded = await db.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.maDH);
        Assert.True(reloaded.canHoanTien);
        Assert.Equal(PaymentStatus.ChuaThanhToan, reloaded.trangThaiThanhToan);
        var tx = await db.GiaoDichNganHangs.SingleAsync(x => x.MaGiaoDich == "TX-CANCELLED");
        Assert.Equal(BankTransactionStatus.CanHoanTien, tx.TrangThaiXuLy);
    }

    [Theory]
    [InlineData(450000)]
    [InlineData(550000)]
    public async Task MismatchedAmount_FlagsCanXuLyTay(decimal receivedAmount)
    {
        var (svc, db, order) = CreateScenario(amount: 500000m);
        using var _ = db;

        var (body, ts, sig) = Sign(new { transactionId = $"TX-AMT-{receivedAmount}", amount = receivedAmount, description = $"BASAU {order.MaHienThi}" });
        var res = await svc.ProcessSignedAsync(body, ts, sig);

        Assert.Equal(200, res.StatusCode);
        Assert.Equal("manual_review", res.Outcome);
        var reloaded = await db.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == order.maDH);
        Assert.True(reloaded.canXuLyThanhToan);
        Assert.Equal(PaymentStatus.ChuaThanhToan, reloaded.trangThaiThanhToan);
    }

    [Fact]
    public async Task GetPaymentStatusAsync_AntiIdor_OnlyOwnerCanRead()
    {
        var (_, db, order) = CreateScenario();
        using var _ = db;

        var orderSvc = new OrderService(db, new ProductPricingService(), new Mock<INotificationService>().Object,
            new Mock<IOrderEmailQueue>().Object, NullLogger<OrderService>.Instance);

        var ownerStatus = await orderSvc.GetPaymentStatusAsync(order.maKH, order.maDH);
        Assert.NotNull(ownerStatus);
        Assert.False(ownerStatus!.DaThanhToan);

        var strangerStatus = await orderSvc.GetPaymentStatusAsync(order.maKH + 999, order.maDH);
        Assert.Null(strangerStatus);
    }
}
