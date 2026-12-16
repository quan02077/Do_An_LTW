using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace DoAnLTW.Tests.Services;

public class OrderLookupAndBannerStoreTests
{
    [Fact]
    public async Task OrderLookup_ExistsAndOwnership()
    {
        using var db = TestDbContextFactory.Create();
        db.DonHangs.Add(new DonHang { maDH = 5, maKH = 2 });
        await db.SaveChangesAsync();
        var svc = new OrderLookupService(db);
        Assert.True(await svc.ExistsAsync(5));
        Assert.False(await svc.ExistsAsync(6));
        Assert.True(await svc.ExistsForCustomerAsync(5, 2));
        Assert.False(await svc.ExistsForCustomerAsync(5, 3));
        Assert.Null(await svc.GetCustomerOrderWithItemsAsync(5, 3));
        Assert.Equal(5, (await svc.GetCustomerOrderWithItemsAsync(5, 2))!.maDH);
    }

    [Fact]
    public async Task OrderLookup_PendingBankOrders_EmptyAndFiltered()
    {
        using var db = TestDbContextFactory.Create();
        var svc = new OrderLookupService(db);
        Assert.Empty(await svc.GetPendingBankTransferOrdersAsync(20));
        db.DonHangs.AddRange(
            new DonHang { maDH = 1, phuongThucThanhToan = PaymentMethod.ChuyenKhoan, trangThai = OrderStatus.ChoDuyet, trangThaiThanhToan = PaymentStatus.ChuaThanhToan, tongTien = 10, tenNguoiNhan = "A" },
            new DonHang { maDH = 2, phuongThucThanhToan = PaymentMethod.ChuyenKhoan, trangThai = OrderStatus.ChoDuyet, trangThaiThanhToan = PaymentStatus.DaThanhToan },
            new DonHang { maDH = 3, phuongThucThanhToan = PaymentMethod.COD, trangThai = OrderStatus.ChoDuyet },
            new DonHang { maDH = 4, phuongThucThanhToan = PaymentMethod.ChuyenKhoan, trangThai = OrderStatus.ChoDuyet, trangThaiThanhToan = PaymentStatus.ChuaThanhToan });
        await db.SaveChangesAsync();
        var list = await svc.GetPendingBankTransferOrdersAsync(1);
        Assert.Equal(4, Assert.Single(list).maDH);
        Assert.Equal([4, 1], (await svc.GetPendingBankTransferOrdersAsync(20)).Select(x => x.maDH));
    }

    [Fact]
    public async Task BannerStore_EmptyThenUploadGetListDelete()
    {
        using var db = TestDbContextFactory.Create();
        var store = new BannerImageStore(db);
        Assert.Empty(await store.ListAsync());
        Assert.Null(await store.GetAsync("tet"));
        Assert.Null(await store.DeleteAsync("tet"));
        await store.SaveUploadAsync("tet", [0xff, 0xd8, 0xff]);
        await store.SaveUploadAsync("tet", [0xff, 0xd8, 0xff, 1]);
        var info = Assert.Single(await store.ListAsync());
        Assert.Equal("upload", info.NguonAnh);
        Assert.Equal(4, (await store.GetAsync("tet"))!.DuLieu.Length);
        Assert.Equal("upload", await store.DeleteAsync("tet"));
        Assert.Empty(await store.ListAsync());
    }

    [Fact]
    public async Task ReviewAdminPage_EmptyAndClamped()
    {
        using var db = TestDbContextFactory.Create();
        var svc = new ReviewService(db);
        var empty = await svc.GetAdminPageAsync(5);
        Assert.Empty(empty.Items);
        Assert.Equal(1, empty.Page);
        Assert.Equal(1, empty.TotalPages);
        db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "T" });
        db.KhachHangs.Add(new KhachHang { maKH = 1, hoTen = "A" });
        for (var i = 1; i <= 21; i++) db.DanhGias.Add(new DanhGia { maDG = i, maTui = 1, maKH = 1, soSao = 5 });
        await db.SaveChangesAsync();
        var last = await svc.GetAdminPageAsync(99);
        Assert.Equal(2, last.TotalPages);
        Assert.Equal(2, last.Page);
        Assert.Single(last.Items);
    }

    [Fact]
    public async Task BagFinder_GetOccasions_OrderedByName()
    {
        using var db = TestDbContextFactory.Create();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var svc = new BagFinderService(db, cache);
        Assert.Empty(await svc.GetOccasionsAsync());
        db.DipTangs.AddRange(new DipTang { Slug = "b", Ten = "B" }, new DipTang { Slug = "a", Ten = "A" });
        await db.SaveChangesAsync();
        Assert.Equal(["A", "B"], (await svc.GetOccasionsAsync()).Select(x => x.Ten));
    }
}
