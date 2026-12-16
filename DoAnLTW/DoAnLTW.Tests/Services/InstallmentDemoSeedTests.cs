using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class InstallmentDemoSeedTests
{
    [Fact]
    public async Task SeedPrice_IsIdempotent_AndPreservesAdminPrice()
    {
        using var db = TestDbContextFactory.Create();
        var product = new TuiXach { tenTui = "Túi đeo vai nữ CHARLES & KEITH", maThuongHieu = 1,
            maLoai = 1, donGia = 1899000m, soLuong = 8 };
        db.TuiXachs.Add(product);
        await db.SaveChangesAsync();

        await DbInitializer.SeedInstallmentDemoPriceAsync(db);
        await DbInitializer.SeedInstallmentDemoPriceAsync(db);
        Assert.Equal(3500000m, product.donGia);
        Assert.Single(db.TuiXachs);

        product.donGia = 4200000m;
        await db.SaveChangesAsync();
        await DbInitializer.SeedInstallmentDemoPriceAsync(db);
        Assert.Equal(4200000m, product.donGia);
    }
}
