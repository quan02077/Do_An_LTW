using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class InstallmentTests
{
    [Fact]
    public void Calculate_ZeroPercent_SplitsEvenlyAndRoundsUpToThousand()
    {
        var quote = InstallmentService.Calculate(3_500_000m, new GoiTraGop { SoThang = 6, LaiSuatNamPhanTram = 0, PhiPhanTram = 0 });
        Assert.Equal(3_500_000m, quote.TongPhaiTra);
        Assert.Equal(584_000m, quote.MoiThang); // 583.333 làm tròn lên 584.000
    }

    [Fact]
    public void Calculate_AddsFeeAndSimpleInterest()
    {
        var quote = InstallmentService.Calculate(6_000_000m, new GoiTraGop { SoThang = 12, LaiSuatNamPhanTram = 12, PhiPhanTram = 1.5m });
        Assert.Equal(90_000m, quote.PhiTraTruoc);
        Assert.Equal(720_000m, quote.TongLai);
        Assert.Equal(6_810_000m, quote.TongPhaiTra);
        Assert.Equal(568_000m, quote.MoiThang); // 567.500 làm tròn lên
    }

    [Fact]
    public async Task Quote_OnlyForPricesFromThreshold_AndOnlyActivePlans()
    {
        using var db = TestDbContextFactory.Create();
        db.GoiTraGops.AddRange(new GoiTraGop { SoThang = 3 }, new GoiTraGop { SoThang = 6, KichHoat = false });
        await db.SaveChangesAsync();
        var service = new InstallmentService(db);
        Assert.Empty(await service.QuoteAsync(2_999_999m));
        Assert.Single(await service.QuoteAsync(3_000_000m));
    }

    [Fact]
    public async Task Save_ValidatesRangesAndUpserts()
    {
        using var db = TestDbContextFactory.Create();
        var service = new InstallmentService(db);
        Assert.False((await service.SaveAsync(5, 0, 0, true)).Success);
        Assert.False((await service.SaveAsync(3, 101, 0, true)).Success);
        Assert.False((await service.SaveAsync(3, 0, 21, true)).Success);
        Assert.True((await service.SaveAsync(3, 5, 1, true)).Success);
        Assert.True((await service.SaveAsync(3, 7, 2, false)).Success);
        var plan = Assert.Single(await service.GetAllAsync());
        Assert.Equal((7m, 2m, false), (plan.LaiSuatNamPhanTram, plan.PhiPhanTram, plan.KichHoat));
    }
}
