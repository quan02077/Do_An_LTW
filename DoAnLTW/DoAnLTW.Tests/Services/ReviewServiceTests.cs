using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class ReviewServiceTests
{
    private static void Seed(DoAnLTW.Data.DbContext_TuiXach db, string status)
    {
        db.KhachHangs.AddRange(new KhachHang { maKH = 1, maTK = 1, hoTen = "Nguyễn Văn An" }, new KhachHang { maKH = 2, maTK = 2, hoTen = "Trần Bình" });
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Túi thử", maLoai = 1, maThuongHieu = 1 });
        db.DonHangs.Add(new DonHang { maDH = 1, maKH = 1, trangThai = status });
        db.ChiTietDonHangs.Add(new ChiTietDonHang { maDH = 1, maTui = 1, soLuong = 1 });
        db.SaveChanges();
    }

    [Theory]
    [InlineData(OrderStatus.ChoDuyet, false)]
    [InlineData(OrderStatus.DaHuy, false)]
    [InlineData(OrderStatus.HoanTat, true)]
    public async Task OnlyCompletedPurchaseCanReview(string status, bool allowed)
    {
        using var db = TestDbContextFactory.Create(); Seed(db, status);
        var service = new ReviewService(db);
        Assert.Equal(allowed, (await service.UpsertAsync(1, 1, 5, "Tốt")).Success);
        Assert.False((await service.UpsertAsync(2, 1, 5, "Tốt")).Success);
    }

    [Fact]
    public async Task UpdateValidationOwnershipAndSummary()
    {
        using var db = TestDbContextFactory.Create(); Seed(db, OrderStatus.HoanTat);
        var service = new ReviewService(db);
        Assert.False((await service.UpsertAsync(1, 1, 0, null)).Success);
        Assert.False((await service.UpsertAsync(1, 1, 6, null)).Success);
        Assert.False((await service.UpsertAsync(1, 1, 5, new string('x', 1001))).Success);
        Assert.True((await service.UpsertAsync(1, 1, 5, "<b>Hay</b>")).Success);
        Assert.True((await service.UpsertAsync(1, 1, 3, "Ổn")).Success);
        Assert.Single(db.DanhGias);
        Assert.False((await service.DeleteAsync(2, db.DanhGias.Single().maDG)).Success);
        var summary = await service.GetSummaryAsync(1);
        Assert.Equal(3, summary.Average);
        Assert.Equal(1, summary.Distribution[2]);
        Assert.Equal("Nguyễn Văn A***", (await service.GetPageAsync(1, 1)).Items.Single().Name);
    }
}
