using DoAnLTW.Data;
using Microsoft.Playwright;

namespace DoAnLTW.E2E;

[CollectionDefinition("browser", DisableParallelization = true)]
public sealed class BrowserCollection : ICollectionFixture<AppFixture> { }

[Collection("browser")]
public sealed class BrowserFlows(AppFixture app)
{
    [E2EFact] public Task VietnameseDateInputKeepsIsoFilter() => Run(nameof(VietnameseDateInputKeepsIsoFilter), async page =>
    {
        await Login(page, "admin");
        await page.GotoAsync(app.BaseUrl + "/Admin/Inventory");
        var screenshots = Path.Combine(Path.GetTempPath(), "basau-date-vn-screenshots");
        Directory.CreateDirectory(screenshots);
        await page.ScreenshotAsync(new() { Path = Path.Combine(screenshots, "inventory-before.png"), FullPage = true });
        var visible = page.Locator("#from").Locator("xpath=preceding-sibling::input");
        Assert.Equal("dd/mm/yyyy", await visible.GetAttributeAsync("placeholder"));
        await visible.FillAsync("05122026");
        Assert.Equal("05/12/2026", await visible.InputValueAsync());
        Assert.Equal("2026-12-05", await page.Locator("#from").InputValueAsync());
        await visible.FillAsync("31022026");
        Assert.Equal("31/02/2026", await visible.InputValueAsync());
        Assert.Equal("", await page.Locator("#from").InputValueAsync());
        Assert.False(await visible.EvaluateAsync<bool>("element => element.checkValidity()"));
        await visible.FillAsync("05122026");
        await page.ScreenshotAsync(new() { Path = Path.Combine(screenshots, "inventory-after.png"), FullPage = true });
        await page.GetByRole(AriaRole.Button, new() { Name = "Lọc", Exact = true }).ClickAsync();
        await page.WaitForURLAsync(url => url.Contains("from=2026-12-05"));
    });

    private async Task Run(string name, Func<IPage, Task> action, ViewportSize? viewport = null)
    {
        await using var context = await app.Browser.NewContextAsync(new() { ViewportSize = viewport });
        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(30000);
        try { await action(page); }
        catch
        {
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "TestResults", "e2e");
            Directory.CreateDirectory(dir);
            await page.ScreenshotAsync(new() { Path = Path.Combine(dir, name + "-" + DateTime.UtcNow.Ticks + ".png"), FullPage = true });
            throw;
        }
    }

    private async Task Login(IPage page, string username)
    {
        if (app.TryGetSessionCookies(username, out var cached))
        {
            await page.Context.AddCookiesAsync(cached);
            return;
        }
        await page.GotoAsync(app.BaseUrl + "/Account/Login");
        await page.Locator("#TenDangNhap").FillAsync(username);
        await page.Locator("[name=MatKhau]").FillAsync(Environment.GetEnvironmentVariable("BASAU_E2E_DEMO_PASSWORD") ?? DbInitializer.DemoPassword);
        await page.Locator("form[action*='Login'] button[type=submit]").ClickAsync();
        await page.WaitForURLAsync(url => !url.Contains("/Account/Login"));
        app.SaveSessionCookies(username, await page.Context.CookiesAsync());
    }

    [E2EFact] public Task DemoCustomerLogin() => Run(nameof(DemoCustomerLogin), async page =>
    {
        await page.GotoAsync(app.BaseUrl + "/demo");
        var screenshots = Path.Combine(Path.GetTempPath(), "basau-demo-login-screenshots");
        Directory.CreateDirectory(screenshots);
        await page.SetViewportSizeAsync(390, 844);
        await page.ScreenshotAsync(new() { Path = Path.Combine(screenshots, "demo-390.png"), FullPage = true });
        await page.SetViewportSizeAsync(1280, 900);
        await page.ScreenshotAsync(new() { Path = Path.Combine(screenshots, "demo-1280.png"), FullPage = true });
        await page.Locator("form:has(input[value='minhquan']) button").ClickAsync();
        await page.WaitForURLAsync(app.BaseUrl + "/");
        await page.GotoAsync(app.BaseUrl + "/Account/Profile");
        Assert.Contains("minhquan", await page.Locator("body").InnerTextAsync());
        await page.GotoAsync(app.BaseUrl + "/Admin");
        Assert.Contains("AccessDenied", page.Url);
    });

    [E2EFact] public Task DemoAdminLogin() => Run(nameof(DemoAdminLogin), async page =>
    {
        await page.GotoAsync(app.BaseUrl + "/demo");
        await page.Locator("form:has(input[value='admin']) button").ClickAsync();
        await page.WaitForURLAsync("**/Admin");
        Assert.Contains("/Admin", page.Url);
    });

    [E2EFact] public Task AdminProductBadgeRadioAtMobileAndDesktop() => Run(nameof(AdminProductBadgeRadioAtMobileAndDesktop), async page =>
    {
        await Login(page, "admin");
        var shots = @"C:/Users/kienq/AppData/Local/Temp/p70-shots";
        Directory.CreateDirectory(shots);
        foreach (var width in new[] { 375, 1280 })
        {
            await page.SetViewportSizeAsync(width, width == 375 ? 800 : 900);
            await page.GotoAsync(app.BaseUrl + "/Admin/Product/Add");
            var radios = page.Locator("input[type=radio][name=Badge]");
            Assert.Equal(3, await radios.CountAsync());
            Assert.Equal(0, await page.Locator("select[name=Badge]").CountAsync());
            await page.Locator("label.adm-radio", new() { HasText = "VIP" }).ClickAsync();
            Assert.Equal("VIP", await page.Locator("input[name=Badge]:checked").InputValueAsync());
            await page.Locator("label.adm-radio", new() { HasText = "Cao cấp" }).ClickAsync();
            Assert.Equal("Cao cấp", await page.Locator("input[name=Badge]:checked").InputValueAsync());
            Assert.True(await page.Locator("label.adm-radio").First.EvaluateAsync<double>("e => e.getBoundingClientRect().height") >= 39);
            Assert.False(await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > window.innerWidth + 1"));
            await page.Locator(".adm-radio-group").ScreenshotAsync(new() { Path = Path.Combine(shots, $"after-{width}.png") });
        }
    });

    [E2EFact] public Task AdminOrderCsvButtonAtMobileAndDesktop() => Run(nameof(AdminOrderCsvButtonAtMobileAndDesktop), async page =>
    {
        await Login(page, "admin");
        await page.GotoAsync(app.BaseUrl + "/Admin/AdminOrder?trangThai=Chờ duyệt");
        var button = page.Locator("a[asp-action='Export'], a[href*='/AdminOrder/Export']").First;
        Assert.True(await button.IsVisibleAsync());
        Assert.Contains("trangThai", await button.GetAttributeAsync("href"));
        var screenshots = Path.Combine(Path.GetTempPath(), "basau-order-csv-screenshots");
        Directory.CreateDirectory(screenshots);
        foreach (var width in new[] { 390, 1280 })
        {
            await page.SetViewportSizeAsync(width, width == 390 ? 844 : 900);
            Assert.True(await button.IsVisibleAsync());
            await page.ScreenshotAsync(new() { Path = Path.Combine(screenshots, $"orders-csv-{width}.png"), FullPage = true });
        }
        await using var customerContext = await app.Browser.NewContextAsync();
        var customerPage = await customerContext.NewPageAsync();
        await Login(customerPage, "minhquan");
        await customerPage.GotoAsync(app.BaseUrl + "/Admin/AdminOrder/Export");
        Assert.Contains("AccessDenied", customerPage.Url);
    });

    [E2EFact] public Task RemovedCustomDesignCustomerRouteAndHeader() => Run(nameof(RemovedCustomDesignCustomerRouteAndHeader), async page =>
    {
        Assert.Equal(404, (await page.GotoAsync(app.BaseUrl + "/CustomDesign"))!.Status);
        await page.GotoAsync(app.BaseUrl);
        Assert.Equal(0, await page.Locator("a[href*='CustomDesign']").CountAsync());
    });

    [E2EFact] public Task HomeAndCatalog() => Run(nameof(HomeAndCatalog), async page =>
    {
        var home = await page.GotoAsync(app.BaseUrl);
        Assert.Equal(200, home!.Status);
        var catalog = await page.GotoAsync(app.BaseUrl + "/Catalog");
        Assert.Equal(200, catalog!.Status);
        Assert.Contains("Tất cả túi xách", await page.Locator("h1").InnerTextAsync());
        Assert.True(await page.Locator(".result-count").IsVisibleAsync());
    });

    [E2EFact] public Task SearchAndFilter() => Run(nameof(SearchAndFilter), async page =>
    {
        await page.GotoAsync(app.BaseUrl + "/Catalog?q=ELLY&category=Balo");
        Assert.Contains("Balo", await page.Locator("h1").InnerTextAsync());
        Assert.True(await page.Locator("input[name=category][value='Balo']").IsCheckedAsync());
        Assert.Contains("ELLY", await page.Locator("#main-content").InnerTextAsync());
    });

    [E2EFact] public Task RegistrationValidationAndSuccess() => Run(nameof(RegistrationValidationAndSuccess), async page =>
    {
        await page.GotoAsync(app.BaseUrl + "/Account/Register");
        await page.Locator("#HoTen").FillAsync("A");
        await page.Locator("#TenDangNhap").FillAsync("x");
        await page.Locator("#Email").FillAsync("wrong@example.com");
        await page.Locator("#SoDienThoai").FillAsync("123");
        await page.Locator("[name=MatKhau]").FillAsync("123456");
        await page.Locator("[name=XacNhanMatKhau]").FillAsync("123456");
        await page.Locator("form[action*='Register'] button[type=submit]").ClickAsync();
        Assert.Contains("điện thoại", (await page.Locator("body").InnerTextAsync()).ToLowerInvariant());
        var user = "e2e" + Guid.NewGuid().ToString("N")[..10];
        await page.Locator("#HoTen").FillAsync("Khách kiểm thử");
        await page.Locator("#TenDangNhap").FillAsync(user);
        await page.Locator("#Email").FillAsync(user + "@example.com");
        await page.Locator("#SoDienThoai").FillAsync("0912345678");
        await page.Locator("[name=MatKhau]").FillAsync("123456");
        await page.Locator("[name=XacNhanMatKhau]").FillAsync("123456");
        await page.Locator("form[action*='Register'] button[type=submit]").ClickAsync();
        await page.WaitForURLAsync(app.BaseUrl + "/");
        await page.GotoAsync(app.BaseUrl + "/Account/Profile");
        Assert.Equal(user, await page.Locator("#TenDangNhap").InputValueAsync());
    });

    [E2EFact] public Task WrongPasswordShowsError() => Run(nameof(WrongPasswordShowsError), async page =>
    {
        await page.GotoAsync(app.BaseUrl + "/Account/Login");
        await page.Locator("#TenDangNhap").FillAsync("admin");
        await page.Locator("[name=MatKhau]").FillAsync("incorrect-password");
        await page.Locator("form[action*='Login'] button[type=submit]").ClickAsync();
        Assert.Contains("mật khẩu không đúng", await page.Locator("body").InnerTextAsync());
    });

    [E2EFact] public Task CompareTwoBags() => Run(nameof(CompareTwoBags), async page =>
    {
        await page.GotoAsync(app.BaseUrl + "/Catalog/Compare?add=1");
        await page.GotoAsync(app.BaseUrl + "/Catalog/Compare?add=2");
        Assert.True(await page.Locator("img").CountAsync() >= 2);
        Assert.Contains("so sánh", (await page.Locator("body").InnerTextAsync()).ToLowerInvariant());
    });

    [E2EFact] public Task CustomerCannotEnterAdmin() => Run(nameof(CustomerCannotEnterAdmin), async page =>
    {
        await Login(page, "minhquan");
        await page.GotoAsync(app.BaseUrl + "/Admin");
        Assert.Contains("AccessDenied", page.Url);
    });

    [E2EFact] public Task OrderAndAdminStatus() => Run(nameof(OrderAndAdminStatus), async page =>
    {
        await Login(page, "minhquan");
        await page.GotoAsync(app.BaseUrl + "/Catalog/Detail/1");
        await page.Locator("form[action*='/Cart/Add'] button[type=submit]").ClickAsync();
        await page.GotoAsync(app.BaseUrl + "/Cart");
        Assert.True(await page.Locator(".cart-item").IsVisibleAsync());
        var cartBody = await page.Locator("body").InnerTextAsync();
        Assert.Contains("Phí vận chuyển", cartBody);
        Assert.Contains("Miễn phí", cartBody);
        await page.Locator("#checkoutButton").ClickAsync();
        var checkoutBody = await page.Locator("body").InnerTextAsync();
        Assert.Contains("Phí vận chuyển", checkoutBody);
        Assert.Contains("Miễn phí", checkoutBody);
        await page.Locator("#Checkout_TenNguoiNhan").FillAsync("Khách E2E");
        await page.Locator("#Checkout_SdtNguoiNhan").FillAsync("0901234567");
        await page.Locator("#Checkout_DiaChiNhan").FillAsync("12 Nguyễn Văn Bảo, TP.HCM");
        await page.Locator("#payment-COD").CheckAsync();
        page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await page.Locator("form[action*='/Orders/Checkout'] button[type=submit]").ClickAsync();
        await page.WaitForURLAsync("**/Orders/ConfirmInfo/*");
        var id = int.Parse(page.Url.Split('/').Last());
        var confirmationShots = Path.Combine(Directory.GetCurrentDirectory(), "TestResults", "confirm-info");
        Directory.CreateDirectory(confirmationShots);
        await page.ScreenshotAsync(new() { Path = Path.Combine(confirmationShots, "customer-confirm.png"), FullPage = true });
        await using (var pendingAdmin = await app.Browser.NewContextAsync())
        {
            var pendingPage = await pendingAdmin.NewPageAsync();
            await Login(pendingPage, "admin");
            await pendingPage.GotoAsync(app.BaseUrl + "/Admin/AdminOrder/Detail/" + id);
            Assert.Contains("Chờ khách xác nhận thông tin nhận hàng", await pendingPage.Locator("body").InnerTextAsync());
            Assert.True(await pendingPage.Locator("option[value='Đang giao']").IsDisabledAsync());
            await pendingPage.ScreenshotAsync(new() { Path = Path.Combine(confirmationShots, "admin-pending.png"), FullPage = true });
        }
        await page.Locator("#diaChiNhan").FillAsync("24 Nguyễn Văn Bảo, TP.HCM");
        await page.Locator("button:has-text('Xác nhận thông tin nhận hàng')").ClickAsync();
        await page.WaitForURLAsync("**/Orders/History");
        Assert.Contains("Đã xác nhận thông tin nhận hàng", await page.Locator("body").InnerTextAsync());
        await page.GotoAsync(app.BaseUrl + "/Orders/ConfirmInfo/" + id);
        Assert.Equal(0, await page.Locator("input[name=tenNguoiNhan]").CountAsync());
        await page.ScreenshotAsync(new() { Path = Path.Combine(confirmationShots, "customer-readonly.png"), FullPage = true });
        await page.GotoAsync(app.BaseUrl + "/Orders/History");
        var historyBody = await page.Locator("body").InnerTextAsync();
        Assert.Contains("Phí vận chuyển", historyBody);
        Assert.Contains("Miễn phí", historyBody);
        var orderLink = page.Locator("a[href*='/Orders/PrintSlip/']").First;
        var href = await orderLink.GetAttributeAsync("href");
        Assert.Equal(id, int.Parse(href!.Split('/').Last()));
        var slip = await page.GotoAsync(app.BaseUrl + "/Orders/PrintSlip/" + id);
        Assert.Equal(200, slip!.Status);
        var qr = await page.GotoAsync(app.BaseUrl + "/Orders/OrderQr/" + id);
        Assert.Equal(200, qr!.Status);
        Assert.Equal("image/png", qr.Headers["content-type"]);
        var qrBytes = await qr.BodyAsync();
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, qrBytes[..4]);
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), "basau-order-qr-e2e.png"), qrBytes);
        await page.GotoAsync(app.BaseUrl + "/Admin/ScanOrder");
        Assert.Contains("AccessDenied", page.Url);
        await using (var guest = await app.Browser.NewContextAsync())
        {
            var guestPage = await guest.NewPageAsync();
            await guestPage.GotoAsync(app.BaseUrl + "/Orders/OrderQr/" + id);
            Assert.Contains("/Account/Login", guestPage.Url);
        }
        await using var admin = await app.Browser.NewContextAsync();
        var adminPage = await admin.NewPageAsync();
        await Login(adminPage, "admin");
        Assert.Equal(404, (await adminPage.GotoAsync(app.BaseUrl + "/Admin/CustomDesign"))!.Status);
        await adminPage.GotoAsync(app.BaseUrl + "/Admin");
        Assert.Equal(0, await adminPage.Locator("a[href*='CustomDesign']").CountAsync());
        await adminPage.GotoAsync(app.BaseUrl + "/Admin/AdminOrder");
        Assert.Contains($"DH{id:D2}", await adminPage.Locator("body").InnerTextAsync());
        await adminPage.GotoAsync(app.BaseUrl + "/Admin/ScanOrder");
        Assert.True(await adminPage.EvaluateAsync<bool>("typeof Html5QrcodeScanner === 'function'"));
        await adminPage.Locator("#scan-order-code").FillAsync($"DH{id:D2}");
        await adminPage.Locator("#scan-order-form button").ClickAsync();
        await adminPage.WaitForURLAsync($"**/Admin/AdminOrder/Detail/{id}");
        await adminPage.GotoAsync(app.BaseUrl + "/Admin/AdminOrder/Detail/" + id);
        var adminDetailBody = await adminPage.Locator("body").InnerTextAsync();
        Assert.Contains("Phí vận chuyển", adminDetailBody, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Miễn phí", adminDetailBody, StringComparison.OrdinalIgnoreCase);
        await adminPage.Locator("select[name=trangThai]").SelectOptionAsync(new SelectOptionValue { Label = "Đang giao" });
        await adminPage.Locator("form[action*='UpdateStatus'] button[type=submit]").ClickAsync();
        Assert.Contains("Đang giao", await adminPage.Locator("body").InnerTextAsync());
    });

    [E2EFact] public Task AdminRevenueReport() => Run(nameof(AdminRevenueReport), async page =>
    {
        await Login(page, "admin");
        var response = await page.GotoAsync(app.BaseUrl + "/Admin/Home");
        Assert.Equal(200, response!.Status);
        Assert.Contains("doanh thu", (await page.Locator("body").InnerTextAsync()).ToLowerInvariant());
    });

    [E2EFact] public Task AdminStatCardsSameRowHaveEqualHeight() => Run(nameof(AdminStatCardsSameRowHaveEqualHeight), async page =>
    {
        await Login(page, "admin");
        foreach (var width in new[] { 1280, 1440, 768 })
        {
            await page.SetViewportSizeAsync(width, 900);
            await page.GotoAsync(app.BaseUrl + "/Admin");
            var rows = await page.EvaluateAsync<double[][]>("() => { const rows = {}; document.querySelectorAll('.tf-section-2 .wg-chart-default').forEach(c => { const r = c.getBoundingClientRect(); (rows[Math.round(r.top)] ??= []).push(r.height); }); return Object.values(rows); }");
            Assert.True(rows.Length >= 1 && rows.Sum(r => r.Length) >= 6, $"Expected stat cards at {width}px.");
            foreach (var row in rows) Assert.True(row.Max() - row.Min() <= 1, $"Stat cards in one row differ in height at {width}px: {string.Join(",", row)}.");
        }
    }, new() { Width = 1280, Height = 900 });

    [E2EFact] public Task AdminFilterControlsAndPrimaryButtonsShareHeight() => Run(nameof(AdminFilterControlsAndPrimaryButtonsShareHeight), async page =>
    {
        await Login(page, "admin");
        foreach (var path in new[] { "/Admin/Product", "/Admin/AdminOrder" })
        {
            foreach (var width in new[] { 1280, 1440 })
            {
                await page.SetViewportSizeAsync(width, 900);
                await page.GotoAsync(app.BaseUrl + path);
                var heights = await page.EvaluateAsync<double[]>("() => [...document.querySelectorAll('.main-content form input[name=keyword], .main-content form select, .main-content form button[type=submit], .main-content a.tf-button:not(.style-2)')].filter(e => e.offsetParent && !e.closest('table')).map(e => e.getBoundingClientRect().height)");
                Assert.True(heights.Length >= 3, $"Expected filter controls on {path}.");
                Assert.True(heights.Max() - heights.Min() <= 1, $"Controls on {path} at {width}px differ in height: {string.Join(",", heights)}.");
            }
        }
    }, new() { Width = 1280, Height = 900 });

    [E2EFact] public Task MobileMenuNoHorizontalScroll() => Run(nameof(MobileMenuNoHorizontalScroll), async page =>
    {
        await page.GotoAsync(app.BaseUrl);
        Assert.True(await page.Locator("#mobileMenuToggle").CountAsync() > 0);
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= window.innerWidth"));
    }, new() { Width = 390, Height = 844 });

    [E2EFact] public Task DesktopMenuLinksStayOnOneRow() => Run(nameof(DesktopMenuLinksStayOnOneRow), async page =>
    {
        await page.GotoAsync(app.BaseUrl);
        foreach (var width in new[] { 992, 1100, 1280 })
        {
            await page.SetViewportSizeAsync(width, 800);
            var tops = await page.EvaluateAsync<double[]>("() => [...document.querySelectorAll('#nav-menu .menu-link')].map(a => Math.round(a.getBoundingClientRect().top))");
            Assert.True(tops.Length >= 3, $"Expected menu links at {width}px, got {tops.Length}.");
            Assert.True(tops.All(top => Math.Abs(top - tops[0]) < 1), $"Menu links wrap onto several rows at {width}px: {string.Join(",", tops)}.");
            Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= window.innerWidth"), $"Horizontal page scroll at {width}px.");
        }
    }, new() { Width = 1280, Height = 800 });

    [E2EFact] public Task MenuToggleOnlyBelowLg() => Run(nameof(MenuToggleOnlyBelowLg), async page =>
    {
        await page.GotoAsync(app.BaseUrl);
        var toggle = page.Locator("#mobileMenuToggle");
        await page.SetViewportSizeAsync(1280, 800);
        Assert.False(await toggle.IsVisibleAsync(), "Mobile menu toggle is visible at 1280px.");
        await page.SetViewportSizeAsync(375, 812);
        Assert.True(await toggle.IsVisibleAsync(), "Mobile menu toggle is hidden at 375px.");
    }, new() { Width = 375, Height = 812 });

    [E2EFact] public Task Friendly404() => Run(nameof(Friendly404), async page =>
    {
        var response = await page.GotoAsync(app.BaseUrl + "/missing-e2e-page");
        Assert.Equal(404, response!.Status);
        Assert.Contains("404", await page.Locator("body").InnerTextAsync());
        Assert.True(await page.GetByRole(AriaRole.Link, new() { Name = "Về trang chủ" }).IsVisibleAsync());
    });

    [E2EFact] public Task StoreSettingsAndRemovedShippingPages() => Run(nameof(StoreSettingsAndRemovedShippingPages), async page =>
    {
        await page.GotoAsync(app.BaseUrl);
        var body = await page.Locator("body").InnerTextAsync();
        Assert.Contains("(028) 3816 3318", body);
        Assert.Contains("Miễn phí vận chuyển cho mọi đơn hàng — Hỗ trợ gói quà & viết thiệp theo yêu cầu", body);
        Assert.DoesNotContain("đơn từ 500", body);
        foreach (var path in new[] { "/api/shipping/quote?subTotal=100000", "/Admin/StoreSettings", "/Admin/ShippingFee" })
        {
            var response = await page.GotoAsync(app.BaseUrl + path);
            Assert.Equal(404, response!.Status);
        }
    });

    [E2EFact] public Task AdminSupportInboxSearchAndSort() => Run(nameof(AdminSupportInboxSearchAndSort), async page =>
    {
        async Task SendCustomerSupportMessageAsync(IPage customerPage, string message)
        {
            await customerPage.GotoAsync(app.BaseUrl + "/");
            await customerPage.EvaluateAsync(@"async (text) => {
                const conn = new signalR.HubConnectionBuilder().withUrl('/hubs/support-chat').build();
                await conn.start();
                try {
                    await conn.invoke('SendToStaff', text);
                } finally {
                    await conn.stop();
                }
            }", message);
        }

        await using (var c1 = await app.Browser.NewContextAsync())
        {
            var p1 = await c1.NewPageAsync();
            await Login(p1, "minhquan");
            await SendCustomerSupportMessageAsync(p1, "Tin nhắn từ Minh Quân");
        }

        var user = "chat" + Guid.NewGuid().ToString("N")[..8];
        await using (var c2 = await app.Browser.NewContextAsync())
        {
            var p2 = await c2.NewPageAsync();
            await p2.GotoAsync(app.BaseUrl + "/Account/Register");
            await p2.Locator("#HoTen").FillAsync("Đặng Ngọc Lan");
            await p2.Locator("#TenDangNhap").FillAsync(user);
            await p2.Locator("#Email").FillAsync(user + "@example.com");
            await p2.Locator("#SoDienThoai").FillAsync("0934567890");
            await p2.Locator("[name=MatKhau]").FillAsync("123456");
            await p2.Locator("[name=XacNhanMatKhau]").FillAsync("123456");
            await p2.Locator("form[action*='Register'] button[type=submit]").ClickAsync();
            await p2.WaitForURLAsync(app.BaseUrl + "/");
            await SendCustomerSupportMessageAsync(p2, "Tin nhắn từ Ngọc Lan");
        }

        await Login(page, "admin");
        await page.GotoAsync(app.BaseUrl + "/Admin/SupportChat");
        var items = page.Locator("#scList .sc-item");
        await Assertions.Expect(items).ToHaveCountAsync(2);

        await page.Locator("#scSearch").FillAsync("dang ngoc");
        await Assertions.Expect(items).ToHaveCountAsync(1);
        var text = await items.First.InnerTextAsync();
        Assert.Contains("Đặng Ngọc Lan", text);
        Assert.Contains("0934567890", text);

        await page.Locator("#scSearch").FillAsync("0934.567-890");
        await Assertions.Expect(items).ToHaveCountAsync(1);
        Assert.Contains("Đặng Ngọc Lan", await items.First.InnerTextAsync());

        await page.Locator("#scSearch").FillAsync("khongtontai999");
        await Assertions.Expect(items).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#scListEmpty")).ToHaveTextAsync("Không tìm thấy khách phù hợp.");

        await page.Locator("#scSearch").FillAsync("");
        await Assertions.Expect(items).ToHaveCountAsync(2);
        await page.Locator("#scSort").SelectOptionAsync("name");
        await Assertions.Expect(items.First).ToContainTextAsync("Đặng Ngọc Lan");
    });
}


