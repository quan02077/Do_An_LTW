using Microsoft.EntityFrameworkCore;
using DoAnLTW.Data;
using DoAnLTW.Services;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Hubs;
using DoAnLTW.Services.Chatbot;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.ResponseCompression;
using System.Security.Claims;
using DoAnLTW.Models;
using DoAnLTW.Middleware;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Diagnostics;
using DoAnLTW.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// cấu hình đọc theo thứ tự mặc định của ASP.NET Core: appsettings.json → appsettings.{Environment}.json
// → user-secrets (Development) → biến môi trường → dòng lệnh. Không đọc file .env.

// giá trị placeholder dạng "<điền-khi-deploy>" trong appsettings coi như chưa cấu hình (tính năng tắt hoặc dùng dự phòng).
// Chạy sau mọi nguồn cấu hình (appsettings.Production.json, biến môi trường...) nên giá trị thật luôn thắng.
ConfigPlaceholders.Normalize(builder.Configuration);

// cấu hình cục bộ (appsettings.Local.json, không commit): đặt trước biến môi trường để biến môi trường vẫn thắng.
builder.Configuration.AddLocalSettingsFile(builder.Environment.ContentRootFileProvider);

// add services to the container.
builder.Services.AddControllersWithViews(DoAnLTW.Infrastructure.VietnameseModelBindingMessages.Apply);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BaSau API v1",
        Version = "v1",
        Description = "API JSON của BaSau. Các endpoint có phân quyền dùng cookie đăng nhập; thao tác ghi cần thêm header RequestVerificationToken."
    });
    options.DocInclusionPredicate((_, api) => api.RelativePath?.StartsWith("api/", StringComparison.OrdinalIgnoreCase) == true);
    options.TagActionsBy(api => [api.ActionDescriptor.RouteValues["controller"] ?? "API"]);
    var xmlFile = $"{typeof(Program).Assembly.GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});
builder.Services.AddMemoryCache();
builder.Services.Configure<ExternalApiOptions>(builder.Configuration.GetSection(ExternalApiOptions.SectionName));
var externalApis = builder.Configuration.GetSection(ExternalApiOptions.SectionName).Get<ExternalApiOptions>() ?? new ExternalApiOptions();
// nén Brotli/Gzip cho HTML, CSS, JS, JSON, SVG và mô hình 3D để giảm dung lượng tải và thời gian phản hồi trên host chậm.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["image/svg+xml", "model/gltf-binary", "model/gltf+json"]);
});
builder.Services.AddDbContext<DbContext_TuiXach>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
// tự hủy đơn chuyển khoản quá hạn thanh toán (Orders:BankTransferHoldMinutes, mặc định 30 phút; 0 = tắt)
builder.Services.AddHostedService<PendingPaymentExpiryService>();
builder.Services.AddScoped<HomeRender>();
builder.Services.AddScoped<IHomeRender, CachedHomeRender>();
builder.Services.AddHostedService<StartupWarmup>();
builder.Services.AddSingleton<IProductPricingService, ProductPricingService>();
builder.Services.AddScoped<IProductBadgeService, ProductBadgeService>();
builder.Services.AddScoped<IBagFinderService, BagFinderService>();
builder.Services.AddScoped<IInstallmentService, InstallmentService>();
builder.Services.AddScoped<IEmailVerificationService, EmailVerificationService>();
builder.Services.AddScoped<ICurrentCustomerService, CurrentCustomerService>();
builder.Services.AddSingleton<IPasswordService, PasswordService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IExternalLoginService, ExternalLoginService>();
builder.Services.AddScoped<IRoleManagementService, RoleManagementService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IAdminOrderService, AdminOrderService>();
builder.Services.AddScoped<IAdminStatsService, AdminStatsService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IReadApiService, ReadApiService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IWishlistService, WishlistService>();
builder.Services.AddScoped<IFlashSaleService, CatalogService>();
builder.Services.AddScoped<IPromotionBannerService, PromotionBannerService>();
builder.Services.AddScoped<ISaleCalendarService, SaleCalendarService>();
builder.Logging.AddFilter("System.Net.Http.HttpClient.BannerImageService", LogLevel.Warning);
builder.Services.AddHttpClient<IBannerImageService, BannerImageService>(client =>
{
    client.BaseAddress = new Uri("https://pixabay.com/api/");
    client.Timeout = externalApis.Timeout;
});
builder.Services.AddHostedService<BannerImageSyncService>();
// Ngày lễ đọc từ bộ nhớ hoặc snapshot đi kèm; tác vụ nền làm mới từ Tallyfy khi có mạng.
builder.Services.AddScoped<IVietnamHolidayService, VietnamHolidayService>();
builder.Services.AddHttpClient(NgayLeSyncService.HttpClientName, client =>
{
    client.BaseAddress = new Uri("https://tallyfy.com/");
    client.Timeout = externalApis.Timeout;
});
builder.Services.AddHostedService<NgayLeSyncService>();
builder.Services.AddHostedService<MaXacThucCleanupService>();
builder.Services.Configure<ApiCacheOptions>(builder.Configuration.GetSection(ApiCacheOptions.SectionName));
builder.Services.AddSingleton<IApiCacheService, ApiCacheService>();
builder.Services.AddOptions<DoAnLTW.Infrastructure.StoreSettings>()
    .Bind(builder.Configuration.GetSection(DoAnLTW.Infrastructure.StoreSettings.SectionName))
    .ValidateDataAnnotations()
    .Validate(s => s.Announcement.Link.Length == 0 || s.Announcement.Link.StartsWith('/'), "Announcement.Link must be an internal path or empty.")
    .ValidateOnStart();
builder.Services.AddScoped<IBankWebhookService, BankWebhookService>();
builder.Services.AddScoped<IVietQrService, VietQrService>();
builder.Services.Configure<GeoProxyOptions>(builder.Configuration.GetSection(GeoProxyOptions.SectionName));
builder.Services.AddSingleton<NominatimRateGate>();
var geoProxyOptions = builder.Configuration.GetSection(GeoProxyOptions.SectionName).Get<GeoProxyOptions>() ?? new GeoProxyOptions();
builder.Services.AddHttpClient(GeoProxyService.NominatimClientName, client =>
{
    client.BaseAddress = new Uri(geoProxyOptions.NominatimBaseUrl);
    client.Timeout = externalApis.Timeout;
    client.DefaultRequestHeaders.UserAgent.ParseAdd(geoProxyOptions.UserAgent);
});
builder.Services.AddHttpClient(GeoProxyService.OsmTileClientName, client =>
{
    client.BaseAddress = new Uri(geoProxyOptions.OsmTileBaseUrl);
    client.Timeout = externalApis.Timeout;
    client.DefaultRequestHeaders.UserAgent.ParseAdd(geoProxyOptions.UserAgent);
});
builder.Services.AddScoped<IGeoProxyService, GeoProxyService>();
builder.Services.AddScoped<IPromotionService, PromotionService>();
builder.Services.AddScoped<IOrderTrackingService, OrderTrackingService>();
builder.Services.AddScoped<IOrderLookupService, OrderLookupService>();
builder.Services.AddScoped<IBannerImageStore, BannerImageStore>();
// email xác nhận đơn: EmailService gửi SMTP; OrderEmailQueue chạy nền để bước đặt hàng không phải chờ SMTP
builder.Services.AddSingleton<IEmailService, EmailService>();
builder.Services.AddSingleton<OrderEmailQueue>();
builder.Services.AddSingleton<IOrderEmailQueue>(sp => sp.GetRequiredService<OrderEmailQueue>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<OrderEmailQueue>());
// thông báo đơn hàng thời gian thực (SignalR): NotificationService bọc IHubContext, lỗi gửi không làm hỏng nghiệp vụ.
// giới hạn tường minh (kích thước tin, song song, keep-alive, timeout): xem Hubs/HubLimits.cs; cả hai hub dùng chung giá trị.
builder.Services.AddSignalR(o => HubLimits.Apply(o, builder.Configuration, builder.Environment.IsDevelopment()))
    .AddHubOptions<NotificationHub>(o => HubLimits.Apply(o, builder.Configuration, builder.Environment.IsDevelopment()))
    .AddHubOptions<SupportChatHub>(o => HubLimits.Apply(o, builder.Configuration, builder.Environment.IsDevelopment()));
builder.Services.AddScoped<INotificationService, NotificationService>();

// chat thời gian thực giữa khách hàng và nhân viên (SupportChatHub): lưu lịch sử trong CSDL, giới hạn tốc độ gửi tin theo tài khoản.
builder.Services.AddScoped<ISupportChatService, SupportChatService>();
builder.Services.AddSingleton<SupportChatRateGate>();
// chỉ báo nhân viên trực tuyến (theo số kết nối SignalR của tài khoản nhân viên)
builder.Services.AddSingleton<StaffPresenceTracker>();
builder.Services.AddSingleton<AccountConnectionTracker>();

// chatbot tư vấn túi: truy xuất sản phẩm từ CSDL rồi nhờ Groq (openai/gpt-oss-20b) viết câu tư vấn.
// khóa API đặt bằng user-secrets (Chatbot:Groq:ApiKey); thiếu khóa hoặc AI lỗi thì tự dùng gợi ý từ CSDL.
// token chống giả mạo (CSRF) cho các lời gọi fetch/JSON: gửi trong header thay vì trường form.
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
builder.Services.Configure<ChatbotOptions>(builder.Configuration.GetSection(ChatbotOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ChatLlmGate>();
// Groq là mô hình chính, Gemma (OpenRouter) dự phòng; ChatModelChain thử lần lượt các mô hình đã có khóa.
builder.Services.AddHttpClient<GroqChatClient>();
builder.Services.AddHttpClient<OpenRouterChatClient>();
builder.Services.AddScoped<IChatModelClient>(sp => new ChatModelChain(
    [sp.GetRequiredService<GroqChatClient>(), sp.GetRequiredService<OpenRouterChatClient>()],
    sp.GetRequiredService<ILogger<ChatModelChain>>()));
builder.Services.AddScoped<IChatProductSearch, ChatProductSearch>();
builder.Services.AddScoped<IChatBusinessService, ChatBusinessService>();
builder.Services.AddScoped<IChatHandoffService, ChatHandoffService>();
builder.Services.AddSingleton<ChatHandoffGate>();
builder.Services.AddScoped<IChatbotService, ChatbotService>();

// giới hạn tốc độ riêng cho /api/chat (khách chưa đăng nhập cũng gọi được): theo tên người dùng, không có thì theo IP.
var chatbotOptions = builder.Configuration.GetSection(ChatbotOptions.SectionName).Get<ChatbotOptions>() ?? new ChatbotOptions();
builder.Services.AddRateLimiter(limiter =>
{
    limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    limiter.AddPolicy("api-read", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    limiter.AddPolicy("auth-login", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(1), SegmentsPerWindow = 6, QueueLimit = 0
        }));
    limiter.AddPolicy("auth-email", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 5, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 5, QueueLimit = 0
        }));
    // Đăng ký tách riêng khỏi Quên/Reset mật khẩu: 10 lượt/10 phút/IP để NAT/ký túc xá không bị khóa chung.
    limiter.AddPolicy("auth-register", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 5, QueueLimit = 0
        }));
    limiter.AddPolicy("chat", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.User.Identity?.Name ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = chatbotOptions.PerSessionPerMinute,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0
        }));
    limiter.AddPolicy("chat-handoff", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 3, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 5, QueueLimit = 0
        }));
    limiter.AddPolicy("custom-design", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 3, Window = TimeSpan.FromHours(1), SegmentsPerWindow = 6, QueueLimit = 0
        }));
    limiter.AddPolicy("trade-in", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 3, Window = TimeSpan.FromHours(1), SegmentsPerWindow = 6, QueueLimit = 0
        }));
    limiter.AddPolicy("search-suggest", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 60, Window = TimeSpan.FromMinutes(1), SegmentsPerWindow = 6, QueueLimit = 0
        }));
    limiter.AddPolicy("verify-email", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 5, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 5, QueueLimit = 0
        }));
    limiter.AddPolicy("warranty-lookup", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(10), SegmentsPerWindow = 5, QueueLimit = 0
        }));
    limiter.AddPolicy("geo-reverse", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.User.Identity?.Name ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = geoProxyOptions.ReversePerUserPerMinute,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0
        }));
    limiter.AddPolicy("geo-tile", httpContext => RateLimitPartition.GetSlidingWindowLimiter(
        partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
        factory: _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = geoProxyOptions.TilePerUserPerMinute,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0
        }));
    limiter.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "10";
        var request = context.HttpContext.Request;
        var wantsJson = request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || request.Headers.XRequestedWith == "XMLHttpRequest"
            || request.Headers.Accept.Any(value => value?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true);
        if (!wantsJson && request.Headers.Accept.Any(value => value?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true))
            return;
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("{\"error\":\"Bạn gửi hơi nhanh, vui lòng thử lại sau ít giây.\"}", token);
    };
});

builder.Services.AddHttpContextAccessor();
var googleEnabled = ConfigPlaceholders.IsConfigured(builder.Configuration["Authentication:Google:ClientId"])
    && ConfigPlaceholders.IsConfigured(builder.Configuration["Authentication:Google:ClientSecret"]);
var authentication = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Events.OnValidatePrincipal = async context =>
        {
            if (!int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<DbContext_TuiXach>();
            var current = await db.TaiKhoans.AsNoTracking()
                .Where(x => x.maTK == accountId)
                .Select(x => new { x.vaiTro, x.PhienQuyen })
                .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
            if (current is null)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var claimVersion = context.Principal!.FindFirstValue(TaiKhoan.PermissionVersionClaim);
            var claimRole = context.Principal.FindFirstValue(ClaimTypes.Role);
            if (!int.TryParse(claimVersion, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsedVersion)
                || parsedVersion != current.PhienQuyen
                || claimRole != current.vaiTro)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }
        };
        options.Events.OnRedirectToLogin = context =>
        {
            // API và hub SignalR là kênh gọi bằng script: trả 401 thay vì chuyển hướng sang trang đăng nhập HTML.
            if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            // đã đăng nhập nhưng không đủ quyền (ví dụ khách gọi API của nhân viên): script cần mã 403, không phải trang HTML.
            if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });
if (googleEnabled)
{
    authentication.AddCookie("GoogleExternal", options =>
    {
        options.Cookie.Name = "BaSau.GoogleExternal";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    }).AddGoogle("Google", options =>
    {
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
        options.SignInScheme = "GoogleExternal";
        options.SaveTokens = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            context.Response.Redirect("/Account/Login?googleError=1");
            return Task.CompletedTask;
        };
    });
}

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Demo:QuickLogin:Enabled") && !app.Environment.IsDevelopment())
{
    if (app.Configuration.GetValue<bool>("Demo:QuickLogin:AllowOutsideDevelopment"))
        app.Logger.LogWarning("DEMO QUICK LOGIN IS ENABLED outside Development. Use only a demo machine and demo database.");
    else
        app.Logger.LogWarning("Demo quick login requested outside Development without AllowOutsideDevelopment; endpoints remain disabled.");
}

if (!ConfigPlaceholders.IsConfigured(app.Configuration.GetConnectionString("DefaultConnection")))
    app.Logger.LogError("ConnectionStrings:DefaultConnection chưa được cấu hình (đang là placeholder hoặc rỗng). Tạo appsettings.Production.json từ appsettings.Production.example.json.");

// migrate/seed theo cờ Database:MigrateOnStartup và Database:SeedDemoData (mặc định: bật ở Development, tắt ở môi trường khác).
var dbStartup = DatabaseStartupOptions.From(app.Configuration, app.Environment);
if (dbStartup.MigrateOnStartup || dbStartup.SeedDemoData)
{
    await DbInitializer.InitializeAsync(app.Services, dbStartup);
}

// configure the http request pipeline.
// Sau reverse proxy: chỉ khi ForwardedHeaders:Enabled=true và có KnownProxies mới tin X-Forwarded-*.
var forwardedHeaders = DoAnLTW.Infrastructure.ForwardedHeadersSetup.Build(app.Configuration, app.Logger);
if (forwardedHeaders is not null) app.UseForwardedHeaders(forwardedHeaders);
app.Use(async (context, next) =>
{
    // Gắn trước cả tệp tĩnh và chuyển hướng, giữ giá trị nếu middleware khác đã đặt.
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers.TryAdd("X-Content-Type-Options", "nosniff");
        headers.TryAdd("X-Frame-Options", "SAMEORIGIN");
        headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
        var permissionsPolicy = context.Request.Path.StartsWithSegments("/Admin/ScanOrder", StringComparison.OrdinalIgnoreCase)
            ? "camera=(self), microphone=(), geolocation=(self)"
            : "camera=(), microphone=(), geolocation=(self)";
        headers.TryAdd("Permissions-Policy", permissionsPolicy);
        return Task.CompletedTask;
    });
    await next();
});
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // the default hsts value is 30 days. you may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseResponseCompression();
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// Chỉ dựng trang lỗi cho điều hướng HTML; API, hub và tài nguyên tĩnh giữ nguyên phản hồi thô.
app.UseWhen(context =>
{
    var path = context.Request.Path;
    return context.Request.Headers.Accept.Any(value => value?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true)
        && !new[] { "/api", "/hubs", "/lib", "/css", "/js", "/HinhAnh", "/images", "/models", "/font", "/icon", "/swagger" }
            .Any(segment => path.StartsWithSegments(segment, StringComparison.OrdinalIgnoreCase));
}, branch =>
{
    branch.UseStatusCodePagesWithReExecute("/Home/StatusPage", "?code={0}");
    branch.Use(async (context, next) =>
    {
        await next();
        // Dựng trang cho 404/400/405 và 429 HTML có thân rỗng.
        if (context.Response.StatusCode is not (StatusCodes.Status404NotFound or StatusCodes.Status400BadRequest or StatusCodes.Status405MethodNotAllowed or StatusCodes.Status429TooManyRequests))
        {
            var feature = context.Features.Get<IStatusCodePagesFeature>();
            if (feature != null) feature.Enabled = false;
        }
    });
});
app.UseMiddleware<WebpNegotiationMiddleware>();
// mô hình 3D (.glb/.gltf) dùng cho khung xem túi xoay 360° ở trang chủ: mặc định ASP.NET không biết kiểu file này nên trả 404.
var staticFileTypes = new FileExtensionContentTypeProvider();
staticFileTypes.Mappings[".glb"] = "model/gltf-binary";
staticFileTypes.Mappings[".gltf"] = "model/gltf+json";
staticFileTypes.Mappings[".webp"] = "image/webp";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = staticFileTypes,
    // trình duyệt giữ file tĩnh để các lần tải sau không gọi lại server: file có ?v= (asp-append-version) giữ 1 năm,
    // thư viện bên thứ ba 30 ngày, còn lại (ảnh, mô hình) 1 ngày để vẫn cập nhật kịp khi thay file cùng tên.
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path;
        var seconds = context.Context.Request.Query.ContainsKey("v") ? 31536000
            : path.StartsWithSegments("/lib") ? 2592000
            : 86400;
        context.Context.Response.Headers.CacheControl = $"public,max-age={seconds}";
    }
});

app.Use(async (context, next) =>
{
    if (!googleEnabled && context.Request.Path.StartsWithSegments("/Account/GoogleLogin", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    if (context.Request.Path.StartsWithSegments("/demo", StringComparison.OrdinalIgnoreCase)
        && !DoAnLTW.Infrastructure.DemoQuickLogin.Enabled(app.Configuration, app.Environment))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// hub thông báo thời gian thực (yêu cầu đăng nhập bằng cookie, xem [Authorize] trong NotificationHub)
app.MapHub<NotificationHub>("/hubs/notifications");
// khung chat khách hàng - nhân viên (đăng nhập bắt buộc, xem [Authorize] trong SupportChatHub)
app.MapHub<SupportChatHub>("/hubs/support-chat");

app.MapGet("/OrderTracking", () => Results.Redirect("/Orders/History")).ExcludeFromDescription();
app.MapGet("/OrderTracking/Index", () => Results.Redirect("/Orders/History")).ExcludeFromDescription();

// 1. route cho area admin: /admin => Areas/Admin/Controllers/HomeController.cs
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// 2. route mac dinh cho user: / => Controllers/HomeController.cs
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
