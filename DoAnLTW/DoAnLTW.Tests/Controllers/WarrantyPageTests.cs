using System.Net;
using System.Text.RegularExpressions;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class WarrantyPageTests
{
    private static WebApplicationFactory<Program> CreateFactory(string dbName, TimeProvider? clock = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(options => options.UseInMemoryDatabase(dbName));
                if (clock is not null)
                {
                    foreach (var existing in services.Where(x => x.ServiceType == typeof(TimeProvider)).ToList())
                    {
                        services.Remove(existing);
                    }
                    services.AddSingleton(clock);
                }

                var background = services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList();
                foreach (var service in background) services.Remove(service);
            });
        });

    private static async Task SeedOrdersAsync(WebApplicationFactory<Program> factory, string status)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi đeo vai da thật", maLoai = 1, maThuongHieu = 1, donGia = 1500000, soLuong = 5 });
        db.KhachHangs.AddRange(
            new KhachHang { maKH = 1, maTK = 1, hoTen = "Chủ đơn bí mật", sdt = "0901234567", diaChi = "12 Đường Khách 1" },
            new KhachHang { maKH = 2, maTK = 2, hoTen = "Người khác", sdt = "0988888888", diaChi = "99 Đường Khách 2" });
        db.DonHangs.Add(new DonHang
        {
            maDH = 5,
            maKH = 1,
            ngayDat = new DateTime(2026, 6, 15, 10, 0, 0),
            trangThai = status,
            tongTien = 1500000,
            tenNguoiNhan = "Trần Thị Riêng Tư",
            sdtNguoiNhan = "0912345678",
            diaChiNhan = "456 Đường Bảo Mật, Quận 1",
            phuongThucThanhToan = PaymentMethod.COD,
            ChiTietDonHangs = [new ChiTietDonHang { maTui = 1, soLuong = 1, donGia = 1500000, thanhTien = 1500000 }]
        });
        await db.SaveChangesAsync();
    }

    private static async Task<string> PostLookupAsync(HttpClient client, string maDon, string sdt)
    {
        using var get = await client.GetAsync("/Warranty");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var getHtml = await get.Content.ReadAsStringAsync();
        var token = Regex.Match(getHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        using var post = new HttpRequestMessage(HttpMethod.Post, "/Warranty")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["maDon"] = maDon,
                ["sdt"] = sdt,
                ["__RequestVerificationToken"] = token
            })
        };
        using var response = await client.SendAsync(post);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(OrderStatus.ChoDuyet)]
    [InlineData(OrderStatus.DangGiao)]
    [InlineData(OrderStatus.DaHuy)]
    public async Task PostWarranty_NonCompletedOrder_RendersStatusExplanationWithoutPii(string status)
    {
        using var factory = CreateFactory($"WarrantyIneligible_{Guid.NewGuid():N}");
        await SeedOrdersAsync(factory, status);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        var html = await PostLookupAsync(client, "DH05", "+84 912.345-678");

        Assert.Contains($"Bảo hành áp dụng cho đơn đã hoàn tất. Đơn của bạn đang ở trạng thái '{status}'.", html);
        Assert.DoesNotContain("Đơn chưa đủ điều kiện bảo hành.", html);
        Assert.DoesNotContain("Trần Thị Riêng Tư", html);
        Assert.DoesNotContain("Chủ đơn bí mật", html);
        Assert.DoesNotContain("456 Đường Bảo Mật", html);
        Assert.DoesNotContain("0912345678", html);
    }

    [Fact]
    public async Task PostWarranty_CompletedOrderWithFormattedPhone_RendersRemainingDurationWithoutPii()
    {
        var clock = new MutableClock(new DateTimeOffset(2026, 10, 3, 3, 0, 0, TimeSpan.Zero));
        using var factory = CreateFactory($"WarrantyEligible_{Guid.NewGuid():N}", clock);
        await SeedOrdersAsync(factory, OrderStatus.HoanTat);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        var html = await PostLookupAsync(client, "DH05", "0912 345 678");

        Assert.Contains("Túi đeo vai da thật", html);
        Assert.Contains("Thời gian còn lại", html);
        Assert.Contains("Còn 8 tháng 12 ngày", html);
        Assert.DoesNotContain("Bảo hành áp dụng cho đơn đã hoàn tất.", html);
        Assert.DoesNotContain("Trần Thị Riêng Tư", html);
        Assert.DoesNotContain("456 Đường Bảo Mật", html);
        Assert.DoesNotContain("0912345678", html);
    }

    [Fact]
    public async Task PostWarranty_WrongOrderOrWrongPhone_ReturnsSameFailureMessageWithoutPii()
    {
        using var factory = CreateFactory($"WarrantyFailure_{Guid.NewGuid():N}");
        await SeedOrdersAsync(factory, OrderStatus.HoanTat);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        const string expected = "Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn và số điện thoại nhận hàng.";
        var wrongOrderHtml = await PostLookupAsync(client, "DH999", "0912 345 678");
        var wrongPhoneHtml = await PostLookupAsync(client, "DH05", "0999 999 999");
        var otherCustomerHtml = await PostLookupAsync(client, "DH05", "+84 988 888 888");

        foreach (var html in new[] { wrongOrderHtml, wrongPhoneHtml, otherCustomerHtml })
        {
            Assert.Contains(expected, html);
            Assert.DoesNotContain("Túi đeo vai da thật", html);
            Assert.DoesNotContain("Trần Thị Riêng Tư", html);
            Assert.DoesNotContain("456 Đường Bảo Mật", html);
        }
    }
}
