using DoAnLTW.Controllers;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DoAnLTW.Tests;

public class AccountControllerValidationTests
{
    private static AccountController CreateController(DbContext_TuiXach db) => new(new AccountService(db, new PasswordService(), Moq.Mock.Of<IEmailService>(), new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions())), Microsoft.Extensions.Logging.Abstractions.NullLogger<AccountController>.Instance);
    private const string ExistingUsername = "minhquan";
    private const string ExistingEmail = "minhquan@gmail.com";

    private DbContext_TuiXach CreateAndSeedContext()
    {
        var db = LegacyTestHelpers.CreateInMemoryDbContext();

        var account = new TaiKhoan
        {
            maTK = 1,
            tenDangNhap = ExistingUsername,
            matKhau = "123456",
            vaiTro = Roles.Customer
        };
        db.TaiKhoans.Add(account);

        var customer = new KhachHang
        {
            maKH = 1,
            maTK = 1,
            hoTen = "Nguyễn Nhật Minh Quân",
            email = ExistingEmail,
            sdt = "0901234567",
            diaChi = "TP. Hồ Chí Minh"
        };
        db.KhachHangs.Add(customer);

        db.SaveChanges();
        return db;
    }

    private static RegisterViewModel CreateValidRegistrationRequest() => new()
    {
        TenDangNhap = "hoangnam_99",
        HoTen = "Lê Hoàng Nam",
        Email = "hoangnam@gmail.com",
        SoDienThoai = "0912345678",
        DiaChi = "Hà Nội",
        MatKhau = "Password@123",
        XacNhanMatKhau = "Password@123",
    };

    #region Check Trùng TenDangNhap

    [Theory]
    [InlineData("minhquan")]           // Trùng chính xác
    [InlineData("MINHQUAN")]           // Trùng nhưng viết HOA
    [InlineData("MinhQuan")]           // Trùng chữ hoa chữ thường kết hợp
    [InlineData("  minhquan  ")]       // Trùng kèm khoảng trắng đầu/cuối
    public async Task Register_TenDangNhapDaTonTai_TraVeViewKemModelStateError(string duplicateUsername)
    {
        // Arrange
        using var db = CreateAndSeedContext();
        var controller = CreateController(db);
        LegacyTestHelpers.SetupMockControllerContext(controller);

        var request = CreateValidRegistrationRequest();
        request.TenDangNhap = duplicateUsername;

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(request, viewResult.Model);

        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(request.TenDangNhap)));

        var error = controller.ModelState[nameof(request.TenDangNhap)]!.Errors[0].ErrorMessage;
        Assert.Equal("Tên đăng nhập này đã được sử dụng. Vui lòng chọn tên khác.", error);
    }

    #endregion

    #region Check Trùng Email

    [Theory]
    [InlineData("minhquan@gmail.com")]        // Trùng chính xác
    [InlineData("MINHQUAN@GMAIL.COM")]        // Trùng nhưng viết HOA
    [InlineData("MinhQuan@Gmail.Com")]        // Trùng viết hoa chữ cái đầu
    [InlineData("   minhquan@gmail.com   ")]  // Trùng thừa khoảng trắng đầu/cuối
    public async Task Register_EmailDaTonTai_TraVeViewKemModelStateError(string duplicateEmail)
    {
        // Arrange
        using var db = CreateAndSeedContext();
        var controller = CreateController(db);
        LegacyTestHelpers.SetupMockControllerContext(controller);

        var request = CreateValidRegistrationRequest();
        request.Email = duplicateEmail;

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(request, viewResult.Model);

        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(request.Email)));

        var error = controller.ModelState[nameof(request.Email)]!.Errors[0].ErrorMessage;
        Assert.Equal("Địa chỉ email này đã được đăng ký. Vui lòng chọn email khác hoặc đăng nhập.", error);
    }

    #endregion

    #region Case Đăng Ký Thành Công & Lưu DB

    [Fact]
    public async Task Register_DuLieuHopLeVaKhongTrung_LuuVaoDbVaRedirectTrangChu()
    {
        // Arrange
        using var db = CreateAndSeedContext();
        var controller = CreateController(db);
        LegacyTestHelpers.SetupMockControllerContext(controller);

        var request = CreateValidRegistrationRequest();
        request.TenDangNhap = "  newcustomer_88  "; // Kiểm tra trim()
        request.Email = "  newcustomer@gmail.com  ";

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert 1: Kiểm tra kết quả Redirect
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirectResult.ActionName);
        Assert.Equal("Home", redirectResult.ControllerName);

        // Assert 2: Kiểm tra dữ liệu được lưu thực tế trong InMemory DB
        var savedAccount = await db.TaiKhoans.SingleOrDefaultAsync(x => x.tenDangNhap == "newcustomer_88");
        Assert.NotNull(savedAccount);
        Assert.Equal(Roles.Customer, savedAccount.vaiTro);

        var savedCustomer = await db.KhachHangs.SingleOrDefaultAsync(x => x.email == "newcustomer@gmail.com");
        Assert.NotNull(savedCustomer);
        Assert.Equal(savedAccount.maTK, savedCustomer.maTK);
        Assert.Equal("Lê Hoàng Nam", savedCustomer.hoTen);

        // Assert 3: Kiểm tra giỏ hàng tương ứng đã được khởi tạo tự động
        var savedCart = await db.GioHangs.SingleOrDefaultAsync(x => x.maKH == savedCustomer.maKH);
        Assert.NotNull(savedCart);
    }

    [Fact]
    public async Task Register_ModelStateBanDauKhongHopLe_KhongGoiXuLyDbVaTraVeViewNgay()
    {
        // Arrange
        using var db = CreateAndSeedContext();
        var controller = CreateController(db);
        LegacyTestHelpers.SetupMockControllerContext(controller);

        var request = CreateValidRegistrationRequest();
        controller.ModelState.AddModelError("TenDangNhap", "Lỗi giả lập từ filter model binding");

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert: Trả về view ngay lập tức, số tài khoản trong DB không đổi
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(request, viewResult.Model);
        Assert.Equal(1, await db.TaiKhoans.CountAsync());
    }

    #endregion
}
