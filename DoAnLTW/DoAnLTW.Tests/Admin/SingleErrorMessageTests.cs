using System.ComponentModel.DataAnnotations;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Xunit;

namespace DoAnLTW.Tests;

public class SingleErrorMessageTests
{
    private static List<ValidationResult> Run(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, true);
        return results;
    }

    private static void AssertOneError(List<ValidationResult> results, string member)
    {
        var forMember = results.Where(r => r.MemberNames.Contains(member)).ToList();
        Assert.Single(forMember);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankNamesGiveExactlyOneMessagePerField(string blank)
    {
        AssertOneError(Run(new TypeViewModel { TenLoai = blank }), nameof(TypeViewModel.TenLoai));
        AssertOneError(Run(new BrandViewModel { TenThuongHieu = blank }), nameof(BrandViewModel.TenThuongHieu));
        AssertOneError(Run(new ProductFormViewModel { TenTui = blank, MaLoai = 1, MaThuongHieu = 1, DonGia = 1000m }), nameof(ProductFormViewModel.TenTui));
        AssertOneError(Run(new AddressInput { TenNguoiNhan = blank, Sdt = "0901234567", DiaChi = "1 Lê Lợi" }), nameof(AddressInput.TenNguoiNhan));
        AssertOneError(Run(new AddressInput { TenNguoiNhan = "A", Sdt = "0901234567", DiaChi = blank }), nameof(AddressInput.DiaChi));
    }
}
