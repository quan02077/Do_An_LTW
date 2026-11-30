using System.ComponentModel.DataAnnotations;
using DoAnLTW.Models;
using DoAnLTW.ViewModels;
using Xunit;

namespace DoAnLTW.Tests;

public class ViewModelsValidationTests
{
    private static IList<ValidationResult> ValidateModel(object model)
    {
        var validationResults = new List<ValidationResult>();
        var context = new ValidationContext(model, serviceProvider: null, items: null);
        Validator.TryValidateObject(model, context, validationResults, validateAllProperties: true);
        return validationResults;
    }

    private static RegisterViewModel CreateValidRegisterModel() => new()
    {
        TenDangNhap = "valid_user.01",
        HoTen = "Nguyễn Văn A",
        Email = "test.user@example.com",
        SoDienThoai = "0901234567",
        DiaChi = "123 Đường ABC, TP.HCM",
        MatKhau = "Secret@123",
        XacNhanMatKhau = "Secret@123",
    };

    #region 1. RegisterViewModel Tests

    [Fact]
    public void RegisterViewModel_DuLieuHopLe_ValidationThanhCongKhongCoLoi()
    {
        // Arrange
        var model = CreateValidRegisterModel();

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RegisterViewModel_TenDangNhapRongHoacWhitespace_BaoLoiRequired(string? username)
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.TenDangNhap = username!;

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.TenDangNhap)));
    }

    [Theory]
    [InlineData("ab", false)]                   // min - 1 (2 ký tự) -> Lỗi
    [InlineData("abc", true)]                   // min (3 ký tự) -> Hợp lệ
    [InlineData("user_valid_name", true)]       // Bình thường -> Hợp lệ
    public void RegisterViewModel_TenDangNhapKiemTraDoDaiMin_KetQuaDungKyVong(string username, bool isValid)
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.TenDangNhap = username;

        // Act
        var errors = ValidateModel(model);
        var hasError = errors.Any(e => e.MemberNames.Contains(nameof(model.TenDangNhap)));

        // Assert
        Assert.Equal(!isValid, hasError);
    }

    [Fact]
    public void RegisterViewModel_TenDangNhapDoDaiBienMaxVaMaxCongMot_KetQuaChinhXac()
    {
        // Arrange
        var modelMax = CreateValidRegisterModel();
        modelMax.TenDangNhap = new string('a', 50); // max (50 ký tự)

        var modelMaxPlus1 = CreateValidRegisterModel();
        modelMaxPlus1.TenDangNhap = new string('a', 51); // max + 1 (51 ký tự)

        // Act & Assert
        Assert.Empty(ValidateModel(modelMax));
        Assert.Contains(ValidateModel(modelMaxPlus1), e => e.MemberNames.Contains(nameof(modelMaxPlus1.TenDangNhap)));
    }

    [Theory]
    [InlineData("user@name")]      // Ký tự @ không cho phép
    [InlineData("user name")]      // Khoảng trắng không cho phép
    [InlineData("user#123")]       // Ký tự # không cho phép
    [InlineData("tên_tiếng_việt")] // Ký tự có dấu không khớp regex
    public void RegisterViewModel_TenDangNhapSaiRegex_BaoLoiDinhDang(string invalidUsername)
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.TenDangNhap = invalidUsername;

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.TenDangNhap)));
    }

    [Theory]
    [InlineData("plainaddress")]
    [InlineData("user@")]
    [InlineData("@domain.com")]
    [InlineData("user@@domain.com")]
    public void RegisterViewModel_EmailSaiDinhDang_BaoLoiEmailAddress(string invalidEmail)
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.Email = invalidEmail;

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.Email)));
    }

    [Theory]
    [InlineData("090123456", false)]     // 9 chữ số (min - 1) -> Lỗi
    [InlineData("0901234567", true)]     // 10 chữ số bắt đầu bằng 0 -> Hợp lệ
    [InlineData("09012345678", false)]    // 11 chữ số (max + 1) -> Lỗi
    [InlineData("1901234567", false)]     // 10 chữ số nhưng không bắt đầu bằng 0 -> Lỗi
    [InlineData("090abc4567", false)]     // Chứa ký tự chữ -> Lỗi
    [InlineData("", false)]               // Rỗng -> Lỗi
    public void RegisterViewModel_SoDienThoaiRegexVaDoDai_KetQuaDungKyVong(string phone, bool isValid)
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.SoDienThoai = phone;

        // Act
        var errors = ValidateModel(model);
        var hasPhoneError = errors.Any(e => e.MemberNames.Contains(nameof(model.SoDienThoai)));

        // Assert
        Assert.Equal(!isValid, hasPhoneError);
    }

    [Theory]
    [InlineData("12345", false)]  // 5 ký tự (min - 1) -> Lỗi
    [InlineData("123456", true)]  // 6 ký tự (min) -> Hợp lệ
    public void RegisterViewModel_MatKhauKiemTraDoDaiToiThieu_KetQuaDungKyVong(string password, bool isValid)
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.MatKhau = password;
        model.XacNhanMatKhau = password;

        // Act
        var errors = ValidateModel(model);
        var hasPassError = errors.Any(e => e.MemberNames.Contains(nameof(model.MatKhau)));

        // Assert
        Assert.Equal(!isValid, hasPassError);
    }

    [Fact]
    public void RegisterViewModel_XacNhanMatKhauKhongKhop_BaoLoiCompare()
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.MatKhau = "Password123";
        model.XacNhanMatKhau = "DifferentPassword123";

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.XacNhanMatKhau)));
    }

    [Fact]
    public void RegisterViewModel_DiaChiVuotQua255KyTu_BaoLoiStringLength()
    {
        // Arrange
        var model = CreateValidRegisterModel();
        model.DiaChi = new string('x', 256); // max + 1

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.DiaChi)));
    }

    #endregion

    #region 2. LoginViewModel Tests

    [Theory]
    [InlineData(null, "123456", nameof(LoginViewModel.TenDangNhap))]
    [InlineData("", "123456", nameof(LoginViewModel.TenDangNhap))]
    [InlineData("admin", null, nameof(LoginViewModel.MatKhau))]
    [InlineData("admin", "", nameof(LoginViewModel.MatKhau))]
    public void LoginViewModel_ThieuTruongBatBuoc_BaoLoiRequired(string? username, string? password, string expectedErrorField)
    {
        // Arrange
        var model = new LoginViewModel
        {
            TenDangNhap = username!,
            MatKhau = password!
        };

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Contains(errors, e => e.MemberNames.Contains(expectedErrorField));
    }

    #endregion

    #region 3. ProfileViewModel & ChangePasswordViewModel Tests

    [Fact]
    public void ChangePasswordViewModel_MatKhauMoiKhongKhopXacNhan_BaoLoiCompare()
    {
        // Arrange
        var model = new ChangePasswordViewModel
        {
            MatKhauHienTai = "OldPass123",
            MatKhauMoi = "NewPass123",
            XacNhanMatKhauMoi = "MismatchPass123"
        };

        // Act
        var errors = ValidateModel(model);

        // Assert
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(model.XacNhanMatKhauMoi)));
    }

    #endregion
}
