using DoAnLTW.Services;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("0912345678", "0912345678")]
    [InlineData("0912 345 678", "0912345678")]
    [InlineData(" 0912  345\t678 ", "0912345678")]
    [InlineData("0912.345.678", "0912345678")]
    [InlineData("0912-345-678", "0912345678")]
    [InlineData("(091) 234-5678", "0912345678")]
    [InlineData("(0912).345-678", "0912345678")]
    [InlineData("+84912345678", "0912345678")]
    [InlineData("+84 912 345 678", "0912345678")]
    [InlineData("+840912345678", "0912345678")]
    [InlineData("+84 0912 345 678", "0912345678")]
    [InlineData("(+84) 912.345-678", "0912345678")]
    [InlineData("(+84) 0912.345-678", "0912345678")]
    [InlineData("84912345678", "0912345678")]
    [InlineData("84 912-345.678", "0912345678")]
    [InlineData("840912345678", "0912345678")]
    [InlineData("84 0912345678", "0912345678")]
    [InlineData("+84 28 3812 3456", "02838123456")]
    [InlineData("+84 028 3812 3456", "02838123456")]
    public void Normalize_ValidVariants_ReturnsCanonicalDigits(string input, string expected)
    {
        Assert.Equal(expected, PhoneNumber.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("---")]
    [InlineData("().")]
    [InlineData("abc")]
    [InlineData("091234567a")]
    [InlineData("0912abc678")]
    [InlineData("+1912345678")]
    [InlineData("0912+345678")]
    [InlineData("0912/345/678")]
    [InlineData("0912|345678")]
    [InlineData("0")]
    [InlineData("12345")]
    [InlineData("091234567")]
    [InlineData("+8491234567")]
    [InlineData("+84091234567")]
    [InlineData("8491234567")]
    [InlineData("84091234567")]
    [InlineData("0912345678901234")]
    public void Normalize_InvalidInput_ReturnsNull(string? input)
    {
        Assert.Null(PhoneNumber.Normalize(input));
    }
}
