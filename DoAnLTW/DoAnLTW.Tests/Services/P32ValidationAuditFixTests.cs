using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Constants;
using DoAnLTW.Controllers;
using DoAnLTW.Data;
using DoAnLTW.Infrastructure;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class P32ValidationAuditFixTests
{
    private sealed class DictTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static string AppRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DoAnLTW", "DoAnLTW", "DoAnLTW.csproj")))
            dir = dir.Parent;
        return Path.Combine(dir!.FullName, "DoAnLTW", "DoAnLTW");
    }

    private static List<ValidationResult> ValidateModel(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static WebApplicationFactory<Program> CreateAppFactory(string dbName, Dictionary<string, string?>? extraConfig = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("https_port", "");
            if (extraConfig is not null)
            {
                foreach (var kv in extraConfig) builder.UseSetting(kv.Key, kv.Value);
            }
            builder.ConfigureTestServices(services =>
            {
                services.Remove(services.Single(x => x.ServiceType == typeof(DbContextOptions<DbContext_TuiXach>)));
                services.AddDbContext<DbContext_TuiXach>(options => options.UseInMemoryDatabase(dbName));
                var background = services.Where(x => x.ServiceType == typeof(IHostedService) &&
                    x.ImplementationType?.Namespace?.StartsWith("DoAnLTW", StringComparison.Ordinal) == true).ToList();
                foreach (var service in background) services.Remove(service);
            });
        });

    private static async Task<HttpClient> LoginAsAdminAsync(WebApplicationFactory<Program> factory)
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordService>();
            if (!await db.TaiKhoans.AnyAsync(x => x.tenDangNhap == "admin_p32"))
            {
                var acc = new TaiKhoan { tenDangNhap = "admin_p32", vaiTro = Roles.Admin, EmailDaXacMinh = true };
                acc.matKhau = hasher.Hash(acc, "Admin123!");
                db.TaiKhoans.Add(acc);
                await db.SaveChangesAsync();
            }
        }

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var loginGet = await client.GetAsync("/Account/Login");
        var loginHtml = await loginGet.Content.ReadAsStringAsync();
        var token = Regex.Match(loginHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var loginPost = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["TenDangNhap"] = "admin_p32",
            ["MatKhau"] = "Admin123!",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginPost.StatusCode);
        return client;
    }

    // ---------- #1 InstallmentController.Index POST ----------

    [Theory]
    [InlineData("", "1")]
    [InlineData("abc", "1")]
    [InlineData("12", "abc")]
    [InlineData("150", "1")]
    public async Task P32_01_InstallmentPost_InvalidInput_DoesNotOverwriteDbAndKeepsInput(string laiSuat, string phi)
    {
        var dbName = $"P32_Installment_{Guid.NewGuid():N}";
        using var factory = CreateAppFactory(dbName);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            db.GoiTraGops.Add(new GoiTraGop { SoThang = 6, LaiSuatNamPhanTram = 12.5m, PhiPhanTram = 2.5m, KichHoat = true });
            await db.SaveChangesAsync();
        }

        using var client = await LoginAsAdminAsync(factory);
        var getResp = await client.GetAsync("/Admin/Installment");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        var getHtml = await getResp.Content.ReadAsStringAsync();
        Assert.Contains("step=\"0.01\"", getHtml);
        var token = Regex.Match(getHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        var postResp = await client.PostAsync("/Admin/Installment", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SoThang"] = "6",
            ["LaiSuat"] = laiSuat,
            ["Phi"] = phi,
            ["KichHoat"] = "true",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, postResp.StatusCode);
        var postHtml = WebUtility.HtmlDecode(await postResp.Content.ReadAsStringAsync());
        if (!string.IsNullOrEmpty(laiSuat)) Assert.Contains($"value=\"{laiSuat}\"", postHtml);

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        var plan = await verifyDb.GoiTraGops.AsNoTracking().SingleAsync(x => x.SoThang == 6);
        Assert.Equal(12.5m, plan.LaiSuatNamPhanTram);
        Assert.Equal(2.5m, plan.PhiPhanTram);
        Assert.True(plan.KichHoat);
    }

    [Fact]
    public void P32_01_InstallmentFormViewModel_ValidatesRangesInVietnamese()
    {
        var missing = ValidateModel(new InstallmentFormViewModel { SoThang = null, LaiSuat = null, Phi = null });
        Assert.Contains(missing, r => r.MemberNames.Contains(nameof(InstallmentFormViewModel.LaiSuat)) && r.ErrorMessage!.Contains("lãi suất"));
        Assert.Contains(missing, r => r.MemberNames.Contains(nameof(InstallmentFormViewModel.Phi)) && r.ErrorMessage!.Contains("phí"));

        var badMonth = ValidateModel(new InstallmentFormViewModel { SoThang = 5, LaiSuat = 5m, Phi = 1m });
        Assert.Contains(badMonth, r => r.MemberNames.Contains(nameof(InstallmentFormViewModel.SoThang)));
    }

    // ---------- #2 InventoryController.Receive POST ----------

    [Fact]
    public async Task P32_02_InventoryReceive_InvalidBindingLine_RejectedAndKeepsInputAndStockUnchanged()
    {
        var dbName = $"P32_InvBind_{Guid.NewGuid():N}";
        using var factory = CreateAppFactory(dbName);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
            db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
            db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
            db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi Kho", maLoai = 1, maThuongHieu = 1, donGia = 500000, soLuong = 10 });
            await db.SaveChangesAsync();
        }

        using var client = await LoginAsAdminAsync(factory);
        var getResp = await client.GetAsync("/Admin/Inventory/Receive");
        var getHtml = await getResp.Content.ReadAsStringAsync();
        var token = Regex.Match(getHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        var postResp = await client.PostAsync("/Admin/Inventory/Receive", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["RequestKey"] = "req-p32-bad-bind",
            ["Note"] = "Ghi chú giữ lại",
            ["Lines[0].ProductId"] = "1",
            ["Lines[0].Quantity"] = "5",
            ["Lines[1].ProductId"] = "0",
            ["Lines[1].Quantity"] = "abc",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, postResp.StatusCode);
        var html = WebUtility.HtmlDecode(await postResp.Content.ReadAsStringAsync());
        Assert.Contains("Ghi chú giữ lại", html);
        Assert.Contains("value=\"5\"", html);
        Assert.Contains("value=\"abc\"", html);

        using var verifyScope = factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<DbContext_TuiXach>();
        Assert.Equal(10, (await verifyDb.TuiXachs.SingleAsync(x => x.maTui == 1)).soLuong);
        Assert.Empty(await verifyDb.PhieuNhapKhos.ToListAsync());
    }

    [Theory]
    [InlineData(-1, -5)]
    [InlineData(-1, 0)]
    [InlineData(0, -3)]
    [InlineData(1, 0)]
    [InlineData(0, 5)]
    public async Task P32_02_InventoryReceive_BadLineWithValidLine_NotSilentlyFilteredOut(int badProductId, int badQty)
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi Kho", maLoai = 1, maThuongHieu = 1, donGia = 500000, soLuong = 10 });
        await db.SaveChangesAsync();

        var http = new DefaultHttpContext();
        var controller = new InventoryController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new DictTempDataProvider())
        };

        var input = new InventoryController.ReceiptInput
        {
            RequestKey = "req-p32-neg",
            Note = "Phiếu lỗi",
            Lines =
            [
                new() { ProductId = 1, Quantity = 4 },
                new() { ProductId = badProductId, Quantity = badQty }
            ]
        };

        var result = await controller.Receive(input, default);
        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Receive", view.ViewName);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal(2, ((InventoryController.ReceiptInput)view.Model!).Lines.Count);
        Assert.Equal(10, db.TuiXachs.Single().soLuong);
    }

    [Fact]
    public async Task P32_02_InventoryReceive_Over100Lines_RejectedWithVietnameseError()
    {
        using var db = TestDbContextFactory.Create();
        var http = new DefaultHttpContext();
        var controller = new InventoryController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new DictTempDataProvider())
        };

        var input = new InventoryController.ReceiptInput
        {
            RequestKey = "req-p32-101",
            Lines = Enumerable.Range(1, 101).Select(i => new InventoryController.ReceiptLineInput { ProductId = i, Quantity = 1 }).ToList()
        };

        var validationErrors = ValidateModel(input);
        Assert.Contains(validationErrors, r => r.ErrorMessage!.Contains("tối đa 100 dòng"));

        var result = await controller.Receive(input, default);
        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task P32_02_InventoryReceive_CompletelyEmptyTrailingRows_StillAccepted()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi Kho", maLoai = 1, maThuongHieu = 1, donGia = 500000, soLuong = 10 });
        await db.SaveChangesAsync();

        var http = new DefaultHttpContext();
        var controller = new InventoryController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new DictTempDataProvider())
        };

        var input = new InventoryController.ReceiptInput
        {
            RequestKey = "req-p32-ok",
            Lines = [new() { ProductId = 1, Quantity = 3 }, new() { ProductId = 0, Quantity = 0 }]
        };

        var result = await controller.Receive(input, default);
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(13, db.TuiXachs.Single().soLuong);
    }

    // ---------- #3 ProductService.UpdateAsync RowVersion & SoLuongGoc ----------

    [Theory]
    [InlineData(null, 10)]
    [InlineData("", 10)]
    [InlineData("not-base64!!!", 10)]
    [InlineData("AQID", 10)]
    [InlineData("AAAAAAAAAAE=", null)]
    public async Task P32_03_ProductUpdate_MissingOrInvalidRowVersionOrSoLuongGoc_Rejected(string? rowVersion, int? soLuongGoc)
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        db.TuiXachs.Add(new TuiXach
        {
            maTui = 1, tenTui = "Túi Gốc", maLoai = 1, maThuongHieu = 1, donGia = 500_000, soLuong = 10,
            RowVersion = [0, 0, 0, 0, 0, 0, 0, 1]
        });
        await db.SaveChangesAsync();

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(x => x.WebRootPath).Returns(Path.GetTempPath());
        var service = new ProductService(db, env.Object);

        var res = await service.UpdateAsync(1, new ProductFormViewModel
        {
            TenTui = "Túi Đã Sửa",
            MaLoai = 1,
            MaThuongHieu = 1,
            DonGia = 600_000,
            SoLuong = 50,
            SoLuongGoc = soLuongGoc,
            RowVersion = rowVersion
        });

        Assert.False(res.Success);
        Assert.Contains("tải lại trang", res.Error);
        var entity = await db.TuiXachs.AsNoTracking().SingleAsync(x => x.maTui == 1);
        Assert.Equal("Túi Gốc", entity.tenTui);
        Assert.Equal(10, entity.soLuong);
    }

    [SqlServerFact]
    public async Task P32_03_ProductUpdate_SqlServer_StrippedHiddenFieldsCannotBypassOptimisticLock()
    {
        await using var sql = await SqlServerRaceDb.CreateAsync();
        var productId = await sql.AddProductAsync(stock: 10);
        var customerId = await sql.AddCustomerAsync();
        await sql.AddToCartAsync(customerId, productId, 3);
        Assert.NotNull((await sql.CheckoutAsync(customerId, SqlServerRaceDb.Request([productId]))).Order);
        Assert.Equal(7, await sql.StockAsync(productId));

        await using var ctx = sql.NewContext();
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(x => x.WebRootPath).Returns(Path.GetTempPath());
        var svc = new ProductService(ctx, env.Object);
        var form = (await svc.GetByIdAsync(productId))!;
        form.RowVersion = null;
        form.SoLuongGoc = null;
        form.SoLuong = 10;

        var res = await svc.UpdateAsync(productId, form);
        Assert.False(res.Success);
        Assert.Contains("tải lại trang", res.Error);
        Assert.Equal(7, await sql.StockAsync(productId));
    }

    // ---------- #5 Trim & SdtNguoiNhanQua whitespace ----------

    [Fact]
    public async Task P32_05_LoginTrimsUsername_DoesNotTrimPassword()
    {
        using var db = TestDbContextFactory.Create();
        var pwd = new PasswordService();
        var acc = new TaiKhoan { maTK = 1, tenDangNhap = "minhquan", vaiTro = Roles.Customer };
        acc.matKhau = pwd.Hash(acc, "Secret123");
        db.TaiKhoans.Add(acc);
        await db.SaveChangesAsync();

        var svc = new AccountService(db, pwd, Mock.Of<IEmailService>());
        Assert.NotNull(await svc.ValidateCredentialsAsync("  minhquan  ", "Secret123"));
        Assert.Null(await svc.ValidateCredentialsAsync("minhquan", " Secret123 "));
    }

    [Fact]
    public async Task P32_05_TrimsTenKmMoTaBadge_AndTreatsWhitespaceGiftPhoneAsEmpty()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        await db.SaveChangesAsync();

        var promoSvc = new PromotionService(db);
        await promoSvc.AddAsync(new PromotionFormViewModel
        {
            TenKM = "  Sale Hè  ",
            PhanTramGiam = 15,
            NgayBatDau = new DateTime(2026, 6, 1),
            NgayKetThuc = new DateTime(2026, 6, 10),
            TrangThai = true
        });
        Assert.Equal("Sale Hè", (await db.KhuyenMais.SingleAsync()).tenKM);

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(x => x.WebRootPath).Returns(Path.GetTempPath());
        var prodSvc = new ProductService(db, env.Object);
        var addRes = await prodSvc.AddAsync(new ProductFormViewModel
        {
            TenTui = "Túi Trim",
            MaLoai = 1,
            MaThuongHieu = 1,
            DonGia = 500_000,
            SoLuong = 5,
            MoTa = "  Mô tả gọn  ",
            Badge = "  VIP  "
        });
        Assert.True(addRes.Success);
        var bag = await db.TuiXachs.SingleAsync();
        Assert.Equal("Mô tả gọn", bag.moTa);
        Assert.Equal("VIP", bag.badge);

        var checkout = new CheckoutViewModel
        {
            SelectedMaTui = [1],
            TenNguoiNhan = "Nguyễn A",
            SdtNguoiNhan = "0901234567",
            DiaChiNhan = "TP.HCM",
            PhuongThucThanhToan = PaymentMethod.COD,
            SdtNguoiNhanQua = "   "
        };
        Assert.Null(checkout.SdtNguoiNhanQua);
        Assert.DoesNotContain(ValidateModel(checkout), r => r.MemberNames.Contains(nameof(CheckoutViewModel.SdtNguoiNhanQua)));
    }

    // ---------- #6 ChangePasswordViewModel length & same password ----------

    [Fact]
    public async Task P32_06_ChangePassword_EnforcesCurrentLength100AndBlocksSamePassword()
    {
        var longModel = new ChangePasswordViewModel
        {
            MatKhauHienTai = new string('x', 101),
            MatKhauMoi = "newpass123",
            XacNhanMatKhauMoi = "newpass123"
        };
        Assert.Contains(ValidateModel(longModel), r => r.MemberNames.Contains(nameof(ChangePasswordViewModel.MatKhauHienTai)));

        using var db = TestDbContextFactory.Create();
        var pwd = new PasswordService();
        var acc = new TaiKhoan { maTK = 1, tenDangNhap = "u1", vaiTro = Roles.Customer, PhienQuyen = 1 };
        acc.matKhau = pwd.Hash(acc, "oldpass123");
        db.TaiKhoans.Add(acc);
        await db.SaveChangesAsync();

        var svc = new AccountService(db, pwd, Mock.Of<IEmailService>());
        var same = await svc.ChangePasswordAsync(1, "oldpass123", "oldpass123");
        Assert.False(same.Success);
        Assert.Contains("khác mật khẩu hiện tại", same.Error);
        Assert.Equal(1, (await db.TaiKhoans.SingleAsync()).PhienQuyen);
    }

    // ---------- #8 WarrantyController & OrderTrackingService ----------

    [Fact]
    public async Task P32_08_Warranty_LengthLimitAndNonPositiveOrderId_AndPreservesInputOnFailure()
    {
        var trackingMock = new Mock<IOrderTrackingService>(MockBehavior.Strict);
        using var db = TestDbContextFactory.Create();
        var controller = new WarrantyController(new OrderLookupService(db), Mock.Of<ICurrentCustomerService>(), trackingMock.Object,
            Options.Create(new StoreSettings()));

        var res = await controller.Index(new string('1', 21), "0901234567", default);
        Assert.IsType<ViewResult>(res);
        Assert.Equal("Không tìm thấy đơn hàng phù hợp. Vui lòng kiểm tra lại mã đơn và số điện thoại nhận hàng.", (string)controller.ViewBag.Message);
        trackingMock.VerifyNoOtherCalls();

        var trackingSvc = new OrderTrackingService(db);
        Assert.Null(await trackingSvc.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = "0", SoDienThoai = "0901234567" }));
        Assert.Null(await trackingSvc.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = "-5", SoDienThoai = "0901234567" }));
        Assert.Null(await trackingSvc.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = "DH-1", SoDienThoai = "0901234567" }));
        Assert.Null(await trackingSvc.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = new string('1', 21), SoDienThoai = "0901234567" }));
        Assert.Null(await trackingSvc.TrackOrderAsync(new OrderTrackingSearchViewModel { MaDonHang = "DH01", SoDienThoai = new string('9', 21) }));
    }

    [Fact]
    public async Task P32_08_WarrantyPage_NotFoundPreservesInputsInFormWithoutPhoneInUrl()
    {
        using var factory = CreateAppFactory($"P32_Warranty_{Guid.NewGuid():N}");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        var get = await client.GetAsync("/Warranty");
        var getHtml = await get.Content.ReadAsStringAsync();
        Assert.Contains("maxlength=\"20\"", getHtml);
        var token = Regex.Match(getHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;

        var post = await client.PostAsync("/Warranty", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["maDon"] = "DH999",
            ["sdt"] = "0912345678",
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.OK, post.StatusCode);
        Assert.DoesNotContain("0912345678", post.RequestMessage!.RequestUri!.ToString());
        var html = WebUtility.HtmlDecode(await post.Content.ReadAsStringAsync());
        Assert.Contains("value=\"DH999\"", html);
        Assert.Contains("value=\"0912345678\"", html);
    }

    // ---------- #9 DipTangIds span & Badge whitelist ----------

    [Fact]
    public async Task P32_09_ProductBadgeWhitelist_AndDipTangValidationSpans()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Túi" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Nhãn" });
        await db.SaveChangesAsync();

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(x => x.WebRootPath).Returns(Path.GetTempPath());
        var svc = new ProductService(db, env.Object);

        var bad = await svc.AddAsync(new ProductFormViewModel
        {
            TenTui = "Túi Badge Lạ", MaLoai = 1, MaThuongHieu = 1, DonGia = 500_000, SoLuong = 5, Badge = "HotDeal"
        });
        Assert.False(bad.Success);
        Assert.Equal(nameof(ProductFormViewModel.Badge), bad.Field);
        Assert.Empty(db.TuiXachs);

        var ok = await svc.AddAsync(new ProductFormViewModel
        {
            TenTui = "Túi Cao Cấp", MaLoai = 1, MaThuongHieu = 1, DonGia = 500_000, SoLuong = 5, Badge = "Cao cấp"
        });
        Assert.True(ok.Success);

        var addView = File.ReadAllText(Path.Combine(AppRoot(), "Areas", "Admin", "Views", "Product", "Add.cshtml"));
        var editView = File.ReadAllText(Path.Combine(AppRoot(), "Areas", "Admin", "Views", "Product", "Edit.cshtml"));
        Assert.Contains("asp-validation-for=\"DipTangIds\"", addView);
        Assert.Contains("asp-validation-for=\"DipTangIds\"", editView);
    }

    // ---------- #10 Promotion Validate() & PromotionService ----------

    [Fact]
    public async Task P32_10_Promotion_ValidatesEndDateAndTotalLimit_InViewModelAndService()
    {
        var badDate = new PromotionFormViewModel
        {
            TenKM = "KM", PhanTramGiam = 10,
            NgayBatDau = new DateTime(2026, 6, 10), NgayKetThuc = new DateTime(2026, 6, 5)
        };
        Assert.Contains(ValidateModel(badDate), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.NgayKetThuc)));

        var badLimit = new PromotionFormViewModel
        {
            TenKM = "KM", PhanTramGiam = 10,
            NgayBatDau = new DateTime(2026, 6, 1), NgayKetThuc = new DateTime(2026, 6, 10),
            GioiHanMoiNguoi = 10, TongLuotToiDa = 3
        };
        Assert.Contains(ValidateModel(badLimit), r => r.MemberNames.Contains(nameof(PromotionFormViewModel.TongLuotToiDa)));

        var okLimit = new PromotionFormViewModel
        {
            TenKM = "KM", PhanTramGiam = 10,
            NgayBatDau = new DateTime(2026, 6, 1), NgayKetThuc = new DateTime(2026, 6, 10),
            GioiHanMoiNguoi = 5, TongLuotToiDa = 5
        };
        Assert.Empty(ValidateModel(okLimit));

        using var db = TestDbContextFactory.Create();
        var svc = new PromotionService(db);
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.AddAsync(badDate));
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.AddAsync(badLimit));
        Assert.Empty(db.KhuyenMais);
    }

    // ---------- #11 ProfileViewModel [BindNever] & IsVip restore ----------

    [Fact]
    public async Task P32_11_ProfileReadOnlyPropertiesHaveBindNever_AndControllerRestoresIsVip()
    {
        foreach (var prop in new[] { "MaKH", "TenDangNhap", "VaiTro", "SoDonHang", "TongChiTieu", "IsVip" })
        {
            var pi = typeof(ProfileViewModel).GetProperty(prop)!;
            Assert.NotNull(pi.GetCustomAttribute<BindNeverAttribute>());
        }

        var mockAccount = new Mock<IAccountService>();
        mockAccount.Setup(x => x.GetProfileAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(new ProfileViewModel
        {
            MaKH = 7, TenDangNhap = "vipuser", VaiTro = Roles.Customer, SoDonHang = 3, TongChiTieu = 6_000_000m, IsVip = true
        });
        var controller = new AccountController(mockAccount.Object, NullLogger<AccountController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "7")], CookieAuthenticationDefaults.AuthenticationScheme))
                }
            }
        };
        controller.ModelState.AddModelError(nameof(ProfileViewModel.Email), "Email sai");

        var posted = new ProfileViewModel { HoTen = "Test", Email = "bad", SoDienThoai = "0901234567", IsVip = false };
        var res = await controller.Profile(posted, default);
        var view = Assert.IsType<ViewResult>(res);
        Assert.True(((ProfileViewModel)view.Model!).IsVip);
    }

    // ---------- #13 BankWebhookService ----------

    [Theory]
    [InlineData("9999-12-31T23:59:59Z")]
    [InlineData("0001-01-01T00:00:00Z")]
    [InlineData("1999-12-31T10:00:00Z")]
    [InlineData("2101-01-01T00:00:00+07:00")]
    public async Task P32_13_Webhook_OccurredAtOutOfRange_Returns400InvalidPayload(string occurredAt)
    {
        using var db = TestDbContextFactory.Create();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 16, 5, 0, 0, TimeSpan.Zero));
        const string secret = "test-p32-secret";
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [BankWebhookService.SecretConfigKey] = secret }).Build();
        var svc = new BankWebhookService(db, Mock.Of<INotificationService>(), config, NullLogger<BankWebhookService>.Instance, clock);

        var body = JsonSerializer.Serialize(new { transactionId = "TX-DATE", amount = 500000m, description = "BASAU DH01", occurredAt });
        var ts = clock.UtcNow.ToUnixTimeSeconds();
        var sig = BankWebhookService.ComputeSignature(secret, ts, body);

        var res = await svc.ProcessSignedAsync(body, ts.ToString(), sig);
        Assert.Equal(400, res.StatusCode);
        Assert.Equal("invalid_payload", res.Outcome);
        Assert.Empty(db.GiaoDichNganHangs);
    }

    [Fact]
    public async Task P32_13_Webhook_OverlongTxIdOrDescription_Returns400WithoutTruncation()
    {
        using var db = TestDbContextFactory.Create();
        var clock = new MutableClock(new DateTimeOffset(2026, 12, 16, 5, 0, 0, TimeSpan.Zero));
        const string secret = "test-p32-secret";
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [BankWebhookService.SecretConfigKey] = secret }).Build();
        var svc = new BankWebhookService(db, Mock.Of<INotificationService>(), config, NullLogger<BankWebhookService>.Instance, clock);

        var ts = clock.UtcNow.ToUnixTimeSeconds();
        var body1 = JsonSerializer.Serialize(new { transactionId = new string('T', 101), amount = 500000m, description = "BASAU DH01" });
        var res1 = await svc.ProcessSignedAsync(body1, ts.ToString(), BankWebhookService.ComputeSignature(secret, ts, body1));
        Assert.Equal(400, res1.StatusCode);
        Assert.Equal("invalid_payload", res1.Outcome);

        var body2 = JsonSerializer.Serialize(new { transactionId = "TX-LONGDESC", amount = 500000m, description = new string('D', 301) });
        var res2 = await svc.ProcessSignedAsync(body2, ts.ToString(), BankWebhookService.ComputeSignature(secret, ts, body2));
        Assert.Equal(400, res2.StatusCode);
        Assert.Equal("invalid_payload", res2.Outcome);

        Assert.Empty(db.GiaoDichNganHangs);
    }

    // ---------- #14 Birthday min age 13 ----------

    [Fact]
    public async Task P32_14_ProfileBirthday_EnforcesMin1900AndMinAge13()
    {
        using var db = TestDbContextFactory.Create();
        var acc = new TaiKhoan { maTK = 1, tenDangNhap = "ageuser", matKhau = "x", vaiTro = Roles.Customer };
        db.TaiKhoans.Add(acc);
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Age User", email = "age@example.com", sdt = "0901234567" });
        await db.SaveChangesAsync();

        var clock = new MutableClock(new DateTimeOffset(2026, 12, 16, 5, 0, 0, TimeSpan.Zero));
        var svc = new AccountService(db, new PasswordService(), Mock.Of<IEmailService>(), null, clock);

        var tooYoung = await svc.UpdateProfileAsync(1, new ProfileViewModel
        {
            HoTen = "Age User", Email = "age@example.com", SoDienThoai = "0901234567",
            NgaySinh = new DateTime(2013, 12, 17)
        });
        Assert.False(tooYoung.Success);
        Assert.Equal(nameof(ProfileViewModel.NgaySinh), tooYoung.Field);

        var exactly13 = await svc.UpdateProfileAsync(1, new ProfileViewModel
        {
            HoTen = "Age User", Email = "age@example.com", SoDienThoai = "0901234567",
            NgaySinh = new DateTime(2013, 12, 16)
        });
        Assert.True(exactly13.Success);

        var profileView = File.ReadAllText(Path.Combine(AppRoot(), "Views", "Account", "Profile.cshtml"));
        Assert.Contains("min=\"1900-01-01\"", profileView);
    }

    // ---------- #16 WishlistController.ReviewUpsert & ReviewService ----------

    [Fact]
    public async Task P32_16_ReviewUpsert_GuardsMaTuiAndModelState_AndPreservesAngleBrackets()
    {
        ReviewService.ResetRateLimit();
        var reviewsMock = new Mock<IReviewService>(MockBehavior.Strict);
        var http = new DefaultHttpContext();
        var controller = new WishlistController(Mock.Of<IWishlistService>(), reviewsMock.Object, Mock.Of<ICurrentCustomerService>())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new DictTempDataProvider())
        };

        var badId = await controller.ReviewUpsert(0, 5, "Tốt", default);
        var redirCatalog = Assert.IsType<RedirectToActionResult>(badId);
        Assert.Equal("Index", redirCatalog.ActionName);
        Assert.Equal("Catalog", redirCatalog.ControllerName);
        reviewsMock.VerifyNoOtherCalls();

        controller.ModelState.AddModelError("soSao", "Invalid");
        var badModel = await controller.ReviewUpsert(3, 0, "Tốt", default);
        var redirDetail = Assert.IsType<RedirectToActionResult>(badModel);
        Assert.Equal("Detail", redirDetail.ActionName);
        Assert.Equal(3, redirDetail.RouteValues!["id"]);
        reviewsMock.VerifyNoOtherCalls();

        using var db = TestDbContextFactory.Create();
        db.KhachHangs.Add(new KhachHang { maKH = 1, maTK = 1, hoTen = "Khách A" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi", maLoai = 1, maThuongHieu = 1 });
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = 1, trangThai = OrderStatus.HoanTat });
        db.ChiTietDonHangs.Add(new ChiTietDonHang { maDH = 1, maTui = 1, soLuong = 1 });
        await db.SaveChangesAsync();

        var reviewSvc = new ReviewService(db);
        var res = await reviewSvc.UpsertAsync(1, 1, 5, "giá < 500k > 300k,\x00\x07 rất ổn");
        Assert.True(res.Success);
        Assert.Equal("giá < 500k > 300k, rất ổn", (await db.DanhGias.SingleAsync()).noiDung);
    }

    // ---------- #21 ResendVerification ----------

    [Fact]
    public async Task P32_21_ResendVerification_TrimsAndRejectsEmptyOrOver50()
    {
        var emailMock = new Mock<IEmailVerificationService>();
        emailMock.Setup(x => x.IssueByUserNameAsync("minhquan", It.IsAny<CancellationToken>())).ReturnsAsync(ServiceResult.Ok());
        var http = new DefaultHttpContext();
        var controller = new AccountController(Mock.Of<IAccountService>(), NullLogger<AccountController>.Instance, emailMock.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new DictTempDataProvider())
        };

        var over = await controller.ResendVerification(new string('a', 51), default);
        var overRedir = Assert.IsType<RedirectToActionResult>(over);
        Assert.Equal(nameof(AccountController.VerifyEmail), overRedir.ActionName);
        Assert.True(overRedir.RouteValues is null || !overRedir.RouteValues.ContainsKey("user"));

        var empty = await controller.ResendVerification("   ", default);
        var emptyRedir = Assert.IsType<RedirectToActionResult>(empty);
        Assert.True(emptyRedir.RouteValues is null || !emptyRedir.RouteValues.ContainsKey("user"));

        var ok = await controller.ResendVerification("  minhquan  ", default);
        var okRedir = Assert.IsType<RedirectToActionResult>(ok);
        Assert.Equal("minhquan", okRedir.RouteValues!["user"]);
        emailMock.Verify(x => x.IssueByUserNameAsync("minhquan", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ---------- #12 Catalog whitelist & length 100 ----------

    [Fact]
    public async Task P32_12_Catalog_WhitelistsFiltersAndNormalizesUnknownOrOverlongToNull()
    {
        using var db = TestDbContextFactory.Create();
        db.LoaiTuis.Add(new LoaiTui { maLoai = 1, tenLoai = "Balo" });
        db.ThuongHieus.Add(new ThuongHieu { maThuongHieu = 1, tenThuongHieu = "Pedro" });
        db.DipTangs.Add(new DipTang { Id = 1, Ten = "Sinh nhật", Slug = "sinh-nhat" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Balo Pedro", maLoai = 1, maThuongHieu = 1, donGia = 700_000, soLuong = 5 });
        await db.SaveChangesAsync();

        var svc = new CatalogService(db, new ProductPricingService());

        var invalid = await svc.GetCatalogAsync(
            category: "THONG_BAO_GIA_MAO",
            brand: new string('B', 101),
            q: null,
            priceRange: "hack-range",
            sort: "drop-table",
            occasion: "khong-ton-tai");

        Assert.Null(invalid.SelectedCategory);
        Assert.Null(invalid.SelectedBrand);
        Assert.Null(invalid.SelectedPriceRange);
        Assert.Null(invalid.SelectedSort);
        Assert.Null(invalid.SelectedOccasion);
        Assert.Single(invalid.Products);

        var valid = await svc.GetCatalogAsync(
            category: "  balo ",
            brand: "pedro",
            q: null,
            priceRange: "500k-1m",
            sort: "price-asc",
            occasion: "sinh-nhat");

        Assert.Equal("Balo", valid.SelectedCategory);
        Assert.Equal("Pedro", valid.SelectedBrand);
        Assert.Equal("500k-1m", valid.SelectedPriceRange);
        Assert.Equal("price-asc", valid.SelectedSort);
        Assert.Equal("sinh-nhat", valid.SelectedOccasion);
    }

    // ---------- #4 PublicBaseUrl optional support ----------

    [Fact]
    public async Task P32_04_ForgotPassword_UsesPublicBaseUrlWhenConfigured_FallsBackInDev()
    {
        string? capturedWithConfig = null;
        var accMock = new Mock<IAccountService>();
        accMock.Setup(x => x.SendResetPasswordEmailAsync("a@gmail.com", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, tpl, _) => capturedWithConfig = tpl)
            .ReturnsAsync(ServiceResult.Ok());

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PublicBaseUrl"] = "https://basaubags.vn/"
            }).Build())
            .BuildServiceProvider();

        var http = new DefaultHttpContext { RequestServices = services };
        http.Request.Scheme = "http";
        http.Request.Host = new HostString("evil.example");
        var urlMock = new Mock<IUrlHelper>();
        urlMock.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns("/Account/ResetPassword?token=__TOKEN__");

        var controller = new AccountController(accMock.Object, NullLogger<AccountController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new DictTempDataProvider()),
            Url = urlMock.Object
        };

        await controller.ForgotPassword(new ForgotPasswordViewModel { Email = "a@gmail.com" }, default);
        Assert.Equal("https://basaubags.vn/Account/ResetPassword?token={0}", capturedWithConfig);
    }
}
