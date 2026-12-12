using System.Security.Claims;
using DoAnLTW.Controllers;
using DoAnLTW.Data;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace DoAnLTW.Tests.Services;

public class VietQrTests
{
    [Fact]
    public void ComputeCrc16Ccitt_MatchesStandardTestVector()
    {
        Assert.Equal("29B1", VietQrPayloadBuilder.ComputeCrc16Ccitt("123456789"));
    }

    [Fact]
    public void BuildPayload_HasValidEmvNapas247StructureAndCrc()
    {
        var payload = VietQrPayloadBuilder.BuildPayload("970407", "19075346034018", 500_000m, "BASAU DH01");

        Assert.True(VietQrPayloadBuilder.VerifyCrc(payload));
        Assert.StartsWith("000201010212", payload);

        var tlvs = ParseTlv(payload);
        Assert.Equal("01", tlvs["00"]);
        Assert.Equal("12", tlvs["01"]);
        Assert.Equal("704", tlvs["53"]);
        Assert.Equal("500000", tlvs["54"]);
        Assert.Equal("VN", tlvs["58"]);
        Assert.Equal(4, tlvs["63"].Length);

        var merchant = ParseTlv(tlvs["38"]);
        Assert.Equal("A000000727", merchant["00"]);
        Assert.Equal("QRIBFTTA", merchant["02"]);

        var beneficiary = ParseTlv(merchant["01"]);
        Assert.Equal("970407", beneficiary["00"]);
        Assert.Equal("19075346034018", beneficiary["01"]);

        var additional = ParseTlv(tlvs["62"]);
        Assert.Equal("BASAU DH01", additional["08"]);
    }

    [Fact]
    public void VerifyCrc_DetectsTamperedPayload()
    {
        var payload = VietQrPayloadBuilder.BuildPayload("TCB", "19075346034018", 250_000m, "BASAU DH09");
        var tampered = payload.Replace("250000", "250001");

        Assert.True(VietQrPayloadBuilder.VerifyCrc(payload));
        Assert.False(VietQrPayloadBuilder.VerifyCrc(tampered));
    }

    [Fact]
    public void BuildPayload_ResolvesBankShortCodeAndSanitizesVietnamese()
    {
        var payload = VietQrPayloadBuilder.BuildPayload("VCB", "0123456789", 100_000m, "Đơn hàng #12");
        var tlvs = ParseTlv(payload);
        var merchant = ParseTlv(tlvs["38"]);
        var beneficiary = ParseTlv(merchant["01"]);
        var additional = ParseTlv(tlvs["62"]);

        Assert.Equal("970436", beneficiary["00"]);
        Assert.Equal("Don hang #12", additional["08"]);
        Assert.True(VietQrPayloadBuilder.VerifyCrc(payload));
    }

    [Fact]
    public async Task VietQrService_GeneratesPngAndCachesInApiCache()
    {
        var dbName = "VietQrTest_" + Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<DbContext_TuiXach>(o => o.UseInMemoryDatabase(dbName));
        using var provider = services.BuildServiceProvider();

        var cache = new ApiCacheService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            Options.Create(new ApiCacheOptions()),
            NullLogger<ApiCacheService>.Instance);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BankTransfer:BankId"] = "970407",
                ["BankTransfer:AccountNo"] = "19075346034018",
                ["BankTransfer:AccountName"] = "NGUYEN NHAT MINH QUAN"
            })
            .Build();

        var qrService = new VietQrService(config, cache, NullLogger<VietQrService>.Instance);
        var payment = new PaymentViewModel(12, 350_000m);

        var png1 = await qrService.GetPaymentQrPngAsync(payment);
        var png2 = await qrService.GetPaymentQrPngAsync(payment);

        Assert.NotNull(png1);
        Assert.True(GeoProxyService.IsValidPng(png1!));
        Assert.Equal(png1, png2);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var row = await db.ApiCaches.SingleAsync();
        Assert.Equal(ApiCacheSources.VietQr, row.Nguon);
        Assert.StartsWith("vietqr:12:", row.Khoa);
        Assert.Equal("image/png", row.ContentType);
    }

    [Fact]
    public async Task OrdersController_PaymentQr_BlocksIdorAndInvalidOrders_AllowsOwner()
    {
        var orderService = new Mock<IOrderService>();
        orderService.Setup(x => x.GetPaymentAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentViewModel(10, 450_000m));
        orderService.Setup(x => x.GetPaymentAsync(2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PaymentViewModel?)null);
        orderService.Setup(x => x.GetPaymentAsync(1, 99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PaymentViewModel?)null);

        var qrService = new Mock<IVietQrService>();
        byte[] fakePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
        qrService.Setup(x => x.GetPaymentQrPngAsync(It.Is<PaymentViewModel>(p => p.MaDH == 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(fakePng);

        var current = new Mock<ICurrentCustomerService>();
        current.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var controller = new OrdersController(Mock.Of<ICartService>(), orderService.Object, current.Object, qrService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1")], "Test"))
                }
            }
        };

        var ownerResult = await controller.PaymentQr(10, CancellationToken.None);
        var file = Assert.IsType<FileContentResult>(ownerResult);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal(fakePng, file.FileContents);
        Assert.Contains("private", controller.Response.Headers.CacheControl.ToString(), StringComparison.OrdinalIgnoreCase);

        // Non-transfer / invalid order -> 404
        Assert.IsType<NotFoundResult>(await controller.PaymentQr(99, CancellationToken.None));

        // Another user (IDOR) -> 404
        current.Setup(x => x.GetRequiredCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(2);
        Assert.IsType<NotFoundResult>(await controller.PaymentQr(10, CancellationToken.None));
    }

    private static Dictionary<string, string> ParseTlv(string raw)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var i = 0;
        while (i < raw.Length)
        {
            var tag = raw.Substring(i, 2);
            var len = int.Parse(raw.Substring(i + 2, 2));
            var val = raw.Substring(i + 4, len);
            result[tag] = val;
            i += 4 + len;
        }
        return result;
    }
}
