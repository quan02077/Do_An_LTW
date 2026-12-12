using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using DoAnLTW.Data;

namespace DoAnLTW.Tests.Controllers;

public class HttpPagesTests
{
    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/Catalog", HttpStatusCode.OK)]
    [InlineData("/Admin", HttpStatusCode.Redirect)]
    [InlineData("/css/catalog.css", HttpStatusCode.OK)]
    public async Task Security_headers_cover_pages_redirects_and_static_files(string path, HttpStatusCode expected)
    {
        using var factory = Factory("Testing");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync(path);
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("SAMEORIGIN", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("camera=(), microphone=(), geolocation=(self)", response.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public async Task Wishlist_requires_login()
    {
        using var factory = Factory("Testing");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/Wishlist");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location?.AbsolutePath);
    }
    private static WebApplicationFactory<Program> Factory(string environment, bool swagger = false) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            if (swagger) builder.UseSetting("Swagger:Enabled", "true");
            builder.UseSetting("https_port", "");
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(options => options.UseInMemoryDatabase("HttpPagesTests"));
                // Các tác vụ nền đồng bộ dữ liệu không liên quan tới phản hồi HTTP.
                var background = services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList();
                foreach (var service in background) services.Remove(service);
            });
        });

    [Theory]
    [InlineData("/khong-ton-tai", true)]
    [InlineData("/api/khong-ton-tai", false)]
    [InlineData("/HinhAnh/khong-co.png", false)]
    public async Task Missing_paths_keep_404_and_only_page_routes_render_html(string path, bool html)
    {
        using var factory = Factory("Testing");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Accept.ParseAdd("text/html");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        if (html) Assert.Contains("Không tìm thấy trang", body);
        else Assert.DoesNotContain("Không tìm thấy trang", body);
    }

    [Fact]
    public async Task Html_antiforgery_error_remains_400_instead_of_not_found()
    {
        using var factory = Factory("Testing");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Account/Login");
        request.Headers.Accept.ParseAdd("text/html");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = "test" });
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Không tìm thấy trang", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Enabled_swagger_contains_only_json_api()
    {
        using var factory = Factory("Testing", swagger: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var json = await client.GetStringAsync("/swagger/v1/swagger.json");
        Assert.Contains("/api/chat", json);
        Assert.Contains("/api/promotions/banner", json);
        Assert.Contains("/api/banner-images/{khoa}", json);
        Assert.Contains("multipart/form-data", json);
        Assert.Contains("\"format\": \"binary\"", json);
        Assert.DoesNotContain("/Catalog", json);
    }

    [Fact]
    public async Task Production_hides_swagger_by_default()
    {
        using var factory = Factory("Testing");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }
}
