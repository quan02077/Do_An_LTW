using System.ComponentModel.DataAnnotations;
using DoAnLTW.Controllers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.RateLimiting;
using Xunit;

namespace DoAnLTW.Tests;

public class AuthBoundaryTests
{
    private static bool Valid(object model) => Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true);

    [Fact]
    public void LoginAndResetInputsRejectOversizedValues()
    {
        Assert.False(Valid(new LoginViewModel { TenDangNhap = new string('x', 51), MatKhau = "secret" }));
        Assert.False(Valid(new LoginViewModel { TenDangNhap = "user", MatKhau = new string('x', 101) }));
        Assert.False(Valid(new ForgotPasswordViewModel { Email = new string('a', 101) + "@example.com" }));
        Assert.False(Valid(new ResetPasswordViewModel { Token = new string('x', 201), MatKhauMoi = "secret1", XacNhanMatKhau = "secret1" }));
    }

    [Theory]
    [InlineData(nameof(AccountController.Login))]
    [InlineData(nameof(AccountController.Register))]
    [InlineData(nameof(AccountController.VerifyEmail))]
    [InlineData(nameof(AccountController.ForgotPassword))]
    [InlineData(nameof(AccountController.ResetPassword))]
    public void PublicAuthPostsHaveRateLimit(string action)
    {
        var methods = typeof(AccountController).GetMethods().Where(m => m.Name == action && m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.HttpPostAttribute), true).Length > 0);
        Assert.All(methods, method => Assert.NotEmpty(method.GetCustomAttributes(typeof(EnableRateLimitingAttribute), true)));
    }

    [Fact]
    public void RegisterUsesOwnPolicyNotSharedWithPasswordRecovery()
    {
        string Policy(string action) => typeof(AccountController).GetMethods()
            .Where(m => m.Name == action && m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.HttpPostAttribute), true).Length > 0)
            .SelectMany(m => m.GetCustomAttributes(typeof(EnableRateLimitingAttribute), true).Cast<EnableRateLimitingAttribute>())
            .Single().PolicyName!;
        Assert.Equal("auth-register", Policy(nameof(AccountController.Register)));
        Assert.NotEqual(Policy(nameof(AccountController.Register)), Policy(nameof(AccountController.ForgotPassword)));
        Assert.NotEqual(Policy(nameof(AccountController.Register)), Policy(nameof(AccountController.ResetPassword)));
    }
}
