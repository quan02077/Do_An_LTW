using System.ComponentModel.DataAnnotations;
using System.Net;
using DoAnLTW.Controllers;
using DoAnLTW.Data;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DoAnLTW.Tests.Controllers;

public class OrderTrackingRedirectTests
{
    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(options => options.UseInMemoryDatabase("OrderTrackingRedirectTests"));
                var background = services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList();
                foreach (var service in background) services.Remove(service);
            });
        });

    [Theory]
    [InlineData("/OrderTracking")]
    [InlineData("/OrderTracking/Index")]
    [InlineData("/OrderTracking?maDon=DH01&sdt=0901234567")]
    public async Task GetOrderTracking_RedirectsToOrdersHistory(string path)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Orders/History", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task PostOrderTracking_DoesNotServePublicLookup()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["MaDonHang"] = "DH01",
            ["SoDienThoai"] = "0901234567"
        });
        using var response = await client.PostAsync("/OrderTracking", content);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task OrdersHistory_RequiresLogin()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/Orders/History");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location;
        Assert.NotNull(location);
        var pathAndQuery = location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
        Assert.StartsWith("/Account/Login", pathAndQuery, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ReturnUrl=%2FOrders%2FHistory", pathAndQuery, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Footer_LinksToOrdersHistory_NotPublicOrderTracking()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        var footerStart = html.IndexOf("<footer", StringComparison.OrdinalIgnoreCase);
        Assert.True(footerStart >= 0);
        var footerHtml = html[footerStart..];
        Assert.Contains("/Orders/History", footerHtml);
        Assert.Contains("Đơn hàng của tôi", footerHtml);
        Assert.DoesNotContain("/OrderTracking", footerHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Tra cứu đơn hàng", footerHtml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ChatApi_RequiresAuthentication()
    {
        Assert.NotEmpty(typeof(ChatApiController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var content = new StringContent("{\"message\":\"đơn hàng của tôi\"}", System.Text.Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/api/chat", content);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("DH1", "0|12345678", false)]
    [InlineData("DH1", "0901234567", true)]
    public void SearchViewModel_StillValidatesFormatForWarrantyLookup(string code, string phone, bool expectedValid)
    {
        var form = new OrderTrackingSearchViewModel { MaDonHang = code, SoDienThoai = phone };
        var valid = Validator.TryValidateObject(form, new ValidationContext(form), new List<ValidationResult>(), true);
        Assert.Equal(expectedValid, valid);
    }
}
