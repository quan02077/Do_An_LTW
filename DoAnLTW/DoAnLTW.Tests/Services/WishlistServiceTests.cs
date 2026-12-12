using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class WishlistServiceTests
{
    [Fact]
    public async Task ToggleAndCustomerIsolation()
    {
        using var db = TestDbContextFactory.Create();
        db.KhachHangs.AddRange(new KhachHang { maKH = 1, maTK = 1 }, new KhachHang { maKH = 2, maTK = 2 });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử" });
        db.SaveChanges();
        var service = new WishlistService(db);
        Assert.True((await service.ToggleAsync(1, 1)).Value!.IsFavorite);
        Assert.Single(await service.GetListAsync(1));
        Assert.Empty(await service.GetListAsync(2));
        Assert.False(await service.IsFavoriteAsync(2, 1));
        Assert.False((await service.ToggleAsync(1, 1)).Value!.IsFavorite);
        Assert.Empty(await service.GetListAsync(1));
    }
}
