using System.ComponentModel.DataAnnotations;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.ViewModels;
using Xunit;

namespace DoAnLTW.Tests.Admin;

public class AdminInputBoundaryTests
{
    private static bool Valid(object model) => Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true);

    [Fact]
    public void ProductRejectsWhitespaceNameAndMissingReferences()
    {
        var model = new ProductFormViewModel { TenTui = "  ", MaLoai = 0, MaThuongHieu = -1, DonGia = 1000, SoLuong = 0 };
        Assert.False(Valid(model));
        model.TenTui = "Túi hợp lệ"; model.MaLoai = 1; model.MaThuongHieu = 1;
        Assert.True(Valid(model));
    }

    [Fact]
    public void PromotionAndCategoryRejectWhitespaceNames()
    {
        Assert.False(Valid(new TypeViewModel { TenLoai = " \t " }));
        Assert.False(Valid(new BrandViewModel { TenThuongHieu = "   " }));
        Assert.False(Valid(new PromotionFormViewModel { TenKM = "   ", PhanTramGiam = 10,
            NgayBatDau = new DateTime(2026, 12, 13), NgayKetThuc = new DateTime(2026, 12, 14) }));
    }
}
