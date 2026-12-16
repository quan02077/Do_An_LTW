using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;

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

    [Theory]
    [InlineData("/Admin/ScanOrder", Roles.Admin, "camera=(self), microphone=(), geolocation=(self)")]
    [InlineData("/admin/scanorder/index", Roles.Staff, "camera=(self), microphone=(), geolocation=(self)")]
    [InlineData("/Admin/Review", Roles.Admin, "camera=(), microphone=(), geolocation=(self)")]
    [InlineData("/", Roles.Admin, "camera=(), microphone=(), geolocation=(self)")]
    public async Task Permissions_policy_allows_camera_only_on_admin_scan_order(string path, string role, string expectedPolicy)
    {
        using var factory = AuthenticatedFactory(Guid.NewGuid().ToString());
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Test-Role", role);
        request.Headers.Add("X-Test-Name", "tester");

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var policy = response.Headers.GetValues("Permissions-Policy").Single();
        Assert.Equal(expectedPolicy, policy);
        Assert.Contains("microphone=()", policy);
    }

    private sealed class HeaderTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Role", out var roleValues) || string.IsNullOrWhiteSpace(roleValues))
                return Task.FromResult(AuthenticateResult.NoResult());

            var accountId = Request.Headers.TryGetValue("X-Test-AccountId", out var idValues) ? idValues.ToString() : "1";
            var name = Request.Headers.TryGetValue("X-Test-Name", out var nameValues) ? nameValues.ToString() : "testuser";
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, accountId),
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Role, roleValues.ToString())
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
        }
    }

    private static WebApplicationFactory<Program> AuthenticatedFactory(string dbName, Action<DbContext_TuiXach>? seed = null)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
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

                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "Test";
                    options.DefaultChallengeScheme = "Test";
                }).AddScheme<AuthenticationSchemeOptions, HeaderTestAuthHandler>("Test", _ => { });
            });
        });
        if (seed != null)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            db.Database.EnsureCreated();
            seed(db);
        }
        return factory;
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

    [Fact]
    public async Task Admin_layout_has_review_link_accessibility_and_review_empty_state()
    {
        using var factory = AuthenticatedFactory(Guid.NewGuid().ToString());
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/Admin/Review");
        request.Headers.Add("X-Test-Role", Roles.Admin);
        request.Headers.Add("X-Test-Name", "admin");

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("href=\"/Admin/Review\"", html);
        Assert.Contains("Đánh giá", html);
        Assert.Contains("lang=\"vi\"", html);
        Assert.DoesNotContain("maximum-scale=1", html);
        Assert.Single(Regex.Matches(html, "<main\\b", RegexOptions.IgnoreCase));
        Assert.Contains("aria-label=\"Tìm kiếm\"", html);
        Assert.Contains("style=\"color:#333\"", html);
        Assert.Contains("Chưa có đánh giá nào.", html);
    }

    [Fact]
    public async Task Customer_pages_have_single_main_valid_aria_wishlist_image_discount_and_redirect_guard()
    {
        var today = DateTime.UtcNow.AddHours(7).Date;
        using var factory = AuthenticatedFactory(Guid.NewGuid().ToString(), db =>
        {
            db.TaiKhoans.Add(new TaiKhoan { maTK = 1, tenDangNhap = "khach1", matKhau = "x", vaiTro = Roles.Customer });
            db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách Thử" });
            db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Basau" });
            db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Tote" });
            db.KhuyenMais.Add(new KhuyenMai { maKM = 1, tenKM = "Giảm 25%", phanTramGiam = 25, ngayBatDau = today.AddDays(-1), ngayKetThuc = today.AddDays(1), trangThai = true });
            db.TuiXachs.AddRange(
                new TuiXach { maTui = 1, tenTui = "Túi Tote Kem", maLoai = 1, maThuongHieu = 1, donGia = 1000000, soLuong = 5, maKM = 1 },
                new TuiXach { maTui = 2, tenTui = "Túi Chưa Thích", maLoai = 1, maThuongHieu = 1, donGia = 500000, soLuong = 3 });
            db.HinhAnhTuis.AddRange(
                new HinhAnhTui { maHinhAnh = 1, maTui = 1, tenHinhAnh = "anh_phu.png", laAnhChinh = false, thuTu = 1 },
                new HinhAnhTui { maHinhAnh = 2, maTui = 1, tenHinhAnh = "anh_chinh.png", laAnhChinh = true, thuTu = 2 });
            db.YeuThichs.Add(new YeuThich { maKH = 1, maTui = 1, ngayThem = DateTime.UtcNow.AddHours(7) });
            db.SaveChanges();
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        // Catalog: single <main>
        var catalogHtml = await client.GetStringAsync("/Catalog");
        Assert.Single(Regex.Matches(catalogHtml, "<main\\b", RegexOptions.IgnoreCase));

        // Detail (logged in, favorited): single <main>, aria-pressed="true", progressbar aria-label/aria-valuemin, fetch redirect guard
        using var detailReq = new HttpRequestMessage(HttpMethod.Get, "/Catalog/Detail/1");
        detailReq.Headers.Add("X-Test-Role", Roles.Customer);
        detailReq.Headers.Add("X-Test-AccountId", "1");
        using var detailRes = await client.SendAsync(detailReq);
        Assert.Equal(HttpStatusCode.OK, detailRes.StatusCode);
        var detailHtml = WebUtility.HtmlDecode(await detailRes.Content.ReadAsStringAsync());
        Assert.Single(Regex.Matches(detailHtml, "<main\\b", RegexOptions.IgnoreCase));
        Assert.Contains("aria-pressed=\"true\"", detailHtml);
        Assert.DoesNotContain("aria-pressed=\"aria-pressed\"", detailHtml);
        Assert.Contains("aria-label=\"Số đánh giá 5 sao\"", detailHtml);
        Assert.Contains("aria-valuemin=\"0\"", detailHtml);
        Assert.Contains("response.redirected", detailHtml);
        Assert.Contains("application/json", detailHtml);

        // Detail (logged in, not favorited): aria-pressed="false"
        using var detail2Req = new HttpRequestMessage(HttpMethod.Get, "/Catalog/Detail/2");
        detail2Req.Headers.Add("X-Test-Role", Roles.Customer);
        detail2Req.Headers.Add("X-Test-AccountId", "1");
        using var detail2Res = await client.SendAsync(detail2Req);
        Assert.Equal(HttpStatusCode.OK, detail2Res.StatusCode);
        var detail2Html = await detail2Res.Content.ReadAsStringAsync();
        Assert.Contains("aria-pressed=\"false\"", detail2Html);

        // Wishlist: single <main>, main image (laAnhChinh) with alt, discounted price (750,000), fetch redirect guard
        using var wishReq = new HttpRequestMessage(HttpMethod.Get, "/Wishlist");
        wishReq.Headers.Add("X-Test-Role", Roles.Customer);
        wishReq.Headers.Add("X-Test-AccountId", "1");
        using var wishRes = await client.SendAsync(wishReq);
        Assert.Equal(HttpStatusCode.OK, wishRes.StatusCode);
        var wishHtml = WebUtility.HtmlDecode(await wishRes.Content.ReadAsStringAsync());
        Assert.Single(Regex.Matches(wishHtml, "<main\\b", RegexOptions.IgnoreCase));
        Assert.Contains("src=\"/HinhAnh/anh_chinh.png\"", wishHtml);
        Assert.Contains("alt=\"Túi Tote Kem\"", wishHtml);
        Assert.True(wishHtml.Contains("750,000") || wishHtml.Contains("750.000"), "Wishlist phải hiển thị giá sau khuyến mãi 750.000 ₫");
        Assert.Contains("response.redirected", wishHtml);
        Assert.Contains("application/json", wishHtml);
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
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Không tìm thấy trang", body);
        Assert.Contains("Yêu cầu không hợp lệ", body);
    }

    [Fact]
    public async Task Html_get_on_post_only_route_returns_vietnamese_405_page_but_api_stays_raw()
    {
        using var factory = Factory("Testing");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/Account/Logout");
        request.Headers.Accept.ParseAdd("text/html");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Contains("không mở trực tiếp được bằng trình duyệt", await response.Content.ReadAsStringAsync());

        using var json = new HttpRequestMessage(HttpMethod.Get, "/Account/Logout");
        using var jsonResponse = await client.SendAsync(json);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, jsonResponse.StatusCode);
        Assert.Empty(await jsonResponse.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("text/html", false, false)]
    [InlineData("application/json", true, false)]
    [InlineData("text/html", true, true)]
    public async Task Rate_limited_login_uses_requested_response_format_and_retry_header(string accept, bool json, bool ajax)
    {
        using var factory = Factory("Testing");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        HttpResponseMessage? rejected = null;
        for (var i = 0; i < 11; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/Account/Login");
            request.Headers.Accept.ParseAdd(accept);
            if (ajax) request.Headers.Add("X-Requested-With", "XMLHttpRequest");
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = "test" });
            var response = await client.SendAsync(request);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                rejected = response;
                break;
            }
            response.Dispose();
        }

        Assert.NotNull(rejected);
        using (rejected)
        {
            Assert.Equal("10", rejected.Headers.GetValues("Retry-After").Single());
            var body = await rejected.Content.ReadAsStringAsync();
            if (json)
            {
                Assert.Equal("application/json", rejected.Content.Headers.ContentType?.MediaType);
                Assert.Contains("\"error\"", body);
                Assert.DoesNotContain("<html", body, StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                Assert.Equal("text/html", rejected.Content.Headers.ContentType?.MediaType);
                Assert.Contains("Bạn thao tác quá nhanh, vui lòng thử lại sau 10 giây", body);
            }
        }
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
