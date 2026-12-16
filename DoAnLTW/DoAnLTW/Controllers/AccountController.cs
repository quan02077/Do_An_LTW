using System.Globalization;
using System.Security.Claims;
using DoAnLTW.Models;
using DoAnLTW.Data;
using DoAnLTW.Infrastructure;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Controllers;

// controller chỉ điều phối: kiểm tra ModelState, gọi service, đặt TempData và redirect.
// toàn bộ truy cập CSDL và quy tắc nghiệp vụ tài khoản nằm trong AccountService.
public class AccountController(IAccountService accountService, ILogger<AccountController> logger, IEmailVerificationService? emailVerification = null, IExternalLoginService? externalLogin = null) : Controller
{
    [HttpGet("/demo")]
    public async Task<IActionResult> Demo(CancellationToken ct)
    {
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var environment = HttpContext.RequestServices.GetRequiredService<IHostEnvironment>();
        if (!DemoQuickLogin.Enabled(config, environment)) return NotFound();

        var allowed = DemoQuickLogin.Accounts(config);
        var db = HttpContext.RequestServices.GetRequiredService<DbContext_TuiXach>();
        var accounts = await db.TaiKhoans.AsNoTracking()
            .Where(x => allowed.Contains(x.tenDangNhap))
            .ToListAsync(ct);
        ViewBag.OutsideDevelopment = !environment.IsDevelopment();
        return View(accounts.OrderBy(x => x.vaiTro == Roles.Customer ? 0 : x.vaiTro == Roles.Staff ? 1 : 2).ToList());
    }

    [HttpPost("/demo/login")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> DemoLogin(string username, CancellationToken ct)
    {
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var environment = HttpContext.RequestServices.GetRequiredService<IHostEnvironment>();
        if (!DemoQuickLogin.Enabled(config, environment)) return NotFound();
        if (string.IsNullOrWhiteSpace(username) || !DemoQuickLogin.Accounts(config).Contains(username, StringComparer.Ordinal))
            return BadRequest();

        var db = HttpContext.RequestServices.GetRequiredService<DbContext_TuiXach>();
        var account = await db.TaiKhoans.AsNoTracking().SingleOrDefaultAsync(x => x.tenDangNhap == username, ct);
        if (account is null) return NotFound();
        await SignInAsync(account);
        logger.LogWarning("Demo quick login: user {User}, role {Role}, IP {IP}", account.tenDangNhap, account.vaiTro, HttpContext.Connection.RemoteIpAddress);
        return account.vaiTro is Roles.Admin or Roles.Staff
            ? RedirectToAction("Index", "Home", new { area = "Admin" })
            : RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl, string? googleError = null)
    {
        ViewBag.GoogleEnabled = GoogleEnabled();
        if (googleError == "1") TempData["AuthError"] = "Không thể đăng nhập bằng Google. Vui lòng thử lại.";
        ModelState.Remove(nameof(LoginViewModel.ReturnUrl));
        ModelState.Remove("returnUrl");
        return View(new LoginViewModel { ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth-login")]
    public IActionResult GoogleLogin(string? returnUrl)
    {
        if (!GoogleEnabled()) return NotFound();
        var safeReturn = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        var callback = Url.Action(nameof(GoogleCallback), "Account", new { returnUrl = safeReturn });
        return Challenge(new AuthenticationProperties { RedirectUri = callback }, "Google");
    }

    [HttpGet]
    public async Task<IActionResult> GoogleCallback(string? returnUrl, CancellationToken ct)
    {
        if (!GoogleEnabled()) return NotFound();
        try
        {
            var auth = await HttpContext.AuthenticateAsync("GoogleExternal");
            if (!auth.Succeeded || auth.Principal is null)
                return GoogleFailure();
            var email = auth.Principal.FindFirstValue(ClaimTypes.Email) ?? auth.Principal.FindFirstValue("email");
            var verified = auth.Principal.FindFirstValue("email_verified") ?? auth.Principal.FindFirstValue("urn:google:email_verified");
            var name = auth.Principal.FindFirstValue(ClaimTypes.Name) ?? auth.Principal.FindFirstValue("name");
            var service = externalLogin ?? HttpContext.RequestServices.GetRequiredService<IExternalLoginService>();
            var result = await service.ResolveAsync(email, string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase), name, ct);
            if (!result.Success)
            {
                TempData["AuthError"] = result.Error;
                return RedirectToAction(nameof(Login));
            }
            var account = result.Value!;
            await SignInAsync(account);
            if (account.vaiTro is Roles.Admin or Roles.Staff)
                return IsAdminAreaUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home", new { area = "Admin" });
            return RedirectToLocal(returnUrl);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Google login callback failed ({ExceptionType})", ex.GetType().Name);
            return GoogleFailure();
        }
        finally
        {
            await HttpContext.SignOutAsync("GoogleExternal");
        }
    }

    private IActionResult GoogleFailure()
    {
        TempData["AuthError"] = "Không thể đăng nhập bằng Google. Vui lòng thử lại.";
        return RedirectToAction(nameof(Login));
    }

    private bool GoogleEnabled()
    {
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        return ConfigPlaceholders.IsConfigured(config["Authentication:Google:ClientId"])
            && ConfigPlaceholders.IsConfigured(config["Authentication:Google:ClientSecret"]);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> Login(LoginViewModel request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(request);

        var account = await accountService.ValidateCredentialsAsync(request.TenDangNhap, request.MatKhau, ct);
        if (account is null)
        {
            ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không đúng.");
            return View(request);
        }

        if (emailVerification?.IsRequired == true && !account.EmailDaXacMinh && account.vaiTro == Roles.Customer)
        {
            // mật khẩu đúng nhưng chưa xác minh email: gửi mã mới (nếu hết thời gian chờ) rồi đưa tới trang nhập mã
            await emailVerification.IssueAsync(account.maTK, false, ct);
            TempData["AuthSuccess"] = "Vui lòng xác minh email trước khi đăng nhập. Chúng tôi đã gửi mã 6 số tới email của bạn.";
            return RedirectToAction(nameof(VerifyEmail), new { user = account.tenDangNhap });
        }

        await SignInAsync(account);

        // tài khoản quản trị (người bán) vào thẳng trang quản trị; chỉ giữ returnUrl khi nó vốn nằm trong khu vực /Admin.
        // khách hàng vẫn về trang họ đang xem hoặc trang chủ.
        if (account.vaiTro is Roles.Admin or Roles.Staff)
        {
            return IsAdminAreaUrl(request.ReturnUrl)
                ? LocalRedirect(request.ReturnUrl!)
                : RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        return RedirectToLocal(request.ReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl) => View(new RegisterViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-register")]
    public async Task<IActionResult> Register(RegisterViewModel request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(request);

        try
        {
            var result = await accountService.RegisterAsync(request, ct);
            if (!result.Success)
            {
                ModelState.AddModelError(result.Field ?? string.Empty, result.Error!);
                return View(request);
            }

            if (emailVerification?.IsRequired == true && !result.Value!.EmailDaXacMinh)
            {
                await emailVerification.IssueAsync(result.Value.maTK, true, ct);
                TempData["AuthSuccess"] = "Đăng ký thành công. Chúng tôi đã gửi mã xác minh 6 số tới email của bạn.";
                return RedirectToAction(nameof(VerifyEmail), new { user = result.Value.tenDangNhap });
            }

            // đăng nhập tự động ngay sau khi đăng ký
            await SignInAsync(result.Value!);
            TempData["AuthSuccess"] = $"Chúc mừng {request.HoTen.Trim()}! Bạn đã đăng ký tài khoản thành công.";
            return RedirectToLocal(request.ReturnUrl);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // chi tiết lỗi chỉ ghi vào log cho lập trình viên; người dùng chỉ thấy câu thông báo chung
            // (ex.Message có thể lộ tên bảng, cột, cấu trúc CSDL).
            logger.LogError(ex, "Lỗi khi đăng ký tài khoản {TenDangNhap}", request.TenDangNhap);
            ModelState.AddModelError(string.Empty, "Không thể tạo tài khoản, vui lòng thử lại sau.");
            return View(request);
        }
    }

    [HttpGet]
    public IActionResult VerifyEmail(string? user) => View(new VerifyEmailViewModel { User = user ?? string.Empty });

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel request, CancellationToken ct)
    {
        if (emailVerification is null || !ModelState.IsValid) return View(request);
        var result = await emailVerification.VerifyAsync(request.User, request.Code, ct);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error ?? EmailVerificationService.Generic); return View(request); }
        TempData["AuthSuccess"] = "Đã xác minh email. Bạn có thể đăng nhập.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, ValidateAntiForgeryToken, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("verify-email")]
    public async Task<IActionResult> ResendVerification(string? user, CancellationToken ct)
    {
        var cleanUser = (user ?? string.Empty).Trim();
        if (cleanUser.Length == 0 || cleanUser.Length > 50)
        {
            TempData["AuthError"] = "Tên đăng nhập không hợp lệ.";
            return RedirectToAction(nameof(VerifyEmail));
        }

        var result = emailVerification is null ? ServiceResult.Ok() : await emailVerification.IssueByUserNameAsync(cleanUser, ct);
        TempData["AuthSuccess"] = result.Success ? "Nếu tài khoản tồn tại và chưa xác minh, mã mới đã được gửi tới email." : result.Error;
        return RedirectToAction(nameof(VerifyEmail), new { user = cleanUser });
    }

    // hồ sơ khách hàng (customer profile)
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        if (!TryGetAccountId(out var maTk)) return await ForceLoginAsync();

        var profile = await accountService.GetProfileAsync(maTk, ct);
        if (profile is null) return await ForceLoginAsync();

        return View(profile);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel request, CancellationToken ct)
    {
        if (!TryGetAccountId(out var maTk)) return await ForceLoginAsync();

        if (ModelState.IsValid)
        {
            var result = await accountService.UpdateProfileAsync(maTk, request, ct);
            if (result.Success)
            {
                TempData["ProfileSuccess"] = "Cập nhật thông tin cá nhân thành công!";
                return RedirectToAction(nameof(Profile));
            }

            ModelState.AddModelError(result.Field ?? string.Empty, result.Error!);
        }

        // hiển thị lại form: các trường chỉ đọc lấy từ CSDL, không tin giá trị client gửi lên.
        var current = await accountService.GetProfileAsync(maTk, ct);
        if (current is null) return await ForceLoginAsync();

        request.MaKH = current.MaKH;
        request.TenDangNhap = current.TenDangNhap;
        request.VaiTro = current.VaiTro;
        request.SoDonHang = current.SoDonHang;
        request.TongChiTieu = current.TongChiTieu;
        request.IsVip = current.IsVip;
        return View(request);
    }

    // đổi mật khẩu từ trang hồ sơ
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            TempData["PasswordError"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                ?? "Dữ liệu đổi mật khẩu không hợp lệ.";
            return RedirectToAction(nameof(Profile));
        }

        if (!TryGetAccountId(out var maTk)) return await ForceLoginAsync();

        var result = await accountService.ChangePasswordAsync(maTk, request.MatKhauHienTai, request.MatKhauMoi, ct);
        if (!result.Success)
        {
            TempData["PasswordError"] = result.Error;
            return RedirectToAction(nameof(Profile));
        }

        var updatedAccount = await accountService.GetAccountAsync(maTk, ct);
        if (updatedAccount is not null)
        {
            await SignInAsync(updatedAccount);
        }

        TempData["ProfileSuccess"] = "Đổi mật khẩu thành công! Mật khẩu mới đã được áp dụng.";
        return RedirectToAction(nameof(Profile));
    }

    // quên mật khẩu & đặt lại mật khẩu
    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-email")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var publicBaseUrl = HttpContext?.RequestServices?.GetService<IConfiguration>()?["PublicBaseUrl"]?.Trim();
        var linkTemplate = !string.IsNullOrWhiteSpace(publicBaseUrl)
            && Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var baseUri)
            && (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps)
            ? $"{publicBaseUrl.TrimEnd('/')}{Url.Action(nameof(ResetPassword), "Account", new { token = "__TOKEN__" })}".Replace("__TOKEN__", "{0}")
            : Url.Action(nameof(ResetPassword), "Account", new { token = "__TOKEN__" }, Request.Scheme)!.Replace("__TOKEN__", "{0}");

        await accountService.SendResetPasswordEmailAsync(model.Email, linkTemplate, ct);

        TempData["AuthSuccess"] = "Đã gửi liên kết đặt lại mật khẩu về email của bạn. Vui lòng kiểm tra hộp thư!";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ResetPassword(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction(nameof(ForgotPassword));
        return View(new ResetPasswordViewModel { Token = token });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth-email")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await accountService.ResetPasswordWithTokenAsync(model.Token, model.MatKhauMoi, ct);
        if (!result.Success)
        {
            TempData["AuthError"] = result.Error;
            return RedirectToAction(nameof(ForgotPassword));
        }

        TempData["AuthSuccess"] = "Đặt lại mật khẩu thành công! Vui lòng đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    // dùng chung cho Login và Register: chỉ một role duy nhất lấy từ cột vaiTro.
    private async Task SignInAsync(TaiKhoan account)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.maTK.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, account.tenDangNhap),
            new(ClaimTypes.Role, account.vaiTro),
            new(TaiKhoan.PermissionVersionClaim, account.PhienQuyen.ToString(CultureInfo.InvariantCulture))
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }

    private bool TryGetAccountId(out int maTk) =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out maTk);

    private async Task<IActionResult> ForceLoginAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    // chỉ chuyển hướng tới URL nội bộ để chống open redirect.
    private bool IsAdminAreaUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
        && (returnUrl.Equals("/Admin", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/Admin/", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith("/Admin?", StringComparison.OrdinalIgnoreCase));

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");
}
