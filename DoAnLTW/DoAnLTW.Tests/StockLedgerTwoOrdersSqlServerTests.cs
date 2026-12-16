using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DoAnLTW.Tests;

public class StockLedgerTwoOrdersSqlServerTests
{
    private static async Task<List<LichSuTonKho>> LedgerForAsync(SqlServerRaceDb env, int maTui)
    {
        await using var ctx = env.NewContext();
        return await ctx.LichSuTonKhos
            .AsNoTracking()
            .Where(x => x.MaTui == maTui)
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    private static DonHang CreateNewOrder(int maKh, TuiXach product, int qty)
    {
        var lineTotal = product.donGia * qty;
        return new DonHang
        {
            maKH = maKh,
            ngayDat = VietnamTime.Now,
            tongTien = lineTotal,
            trangThai = OrderStatus.ChoDuyet,
            diaChiNhan = "HCM",
            tenNguoiNhan = "Khách",
            sdtNguoiNhan = "0901234567",
            phuongThucThanhToan = PaymentMethod.COD,
            trangThaiThanhToan = PaymentStatus.ChuaThanhToan,
            ChiTietDonHangs =
            [
                new ChiTietDonHang
                {
                    maTui = product.maTui,
                    TuiXach = product,
                    soLuong = qty,
                    donGia = product.donGia,
                    thanhTien = lineTotal
                }
            ]
        };
    }

    [SqlServerFact]
    public async Task TwoOrdersSameProduct_CancelledInSingleSaveChanges_CurrentBehavior_MergesIntoSingleLedgerRowOnFirstOrder()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var bagA = await env.AddProductAsync(stock: 10);
        var c1 = await env.AddCustomerAsync();
        var c2 = await env.AddCustomerAsync();
        await env.AddToCartAsync(c1, bagA, 2);
        await env.AddToCartAsync(c2, bagA, 3);

        var order1 = (await env.CheckoutAsync(c1, SqlServerRaceDb.Request([bagA]))).Order!;
        var order2 = (await env.CheckoutAsync(c2, SqlServerRaceDb.Request([bagA]))).Order!;
        Assert.Equal(5, await env.StockAsync(bagA));

        await using (var ctx = env.NewContext())
        {
            var trackedOrders = await ctx.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.TuiXach)
                .Where(d => d.maDH == order1.MaDonHang || d.maDH == order2.MaDonHang)
                .OrderBy(d => d.maDH)
                .ToListAsync();

            var trackedBag = trackedOrders[0].ChiTietDonHangs.Single(ct => ct.maTui == bagA).TuiXach!;
            foreach (var order in trackedOrders)
            {
                order.trangThai = OrderStatus.DaHuy;
                foreach (var item in order.ChiTietDonHangs)
                {
                    trackedBag.soLuong += item.soLuong;
                }
            }

            await ctx.SaveChangesAsync();
        }

        var finalStock = await env.StockAsync(bagA);
        Assert.Equal(10, finalStock);

        var entries = await LedgerForAsync(env, bagA);
        Assert.Equal(4, entries.Count);
        Assert.Equal(finalStock, entries.Sum(x => x.SoLuongThayDoi));
        Assert.Equal(finalStock, entries[^1].TonSau);

        var refundEntries = entries.Skip(3).ToList();
        Assert.Equal(5, refundEntries.Sum(x => x.SoLuongThayDoi));
        Assert.All(refundEntries, e => Assert.Contains(e.MaDH, new int?[] { order1.MaDonHang, order2.MaDonHang }));

        var mergedRefund = Assert.Single(refundEntries);
        Assert.Equal("Hủy hoàn", mergedRefund.Loai);
        Assert.Equal(5, mergedRefund.SoLuongThayDoi);
        Assert.Equal(10, mergedRefund.TonSau);
        Assert.Equal("Đơn hàng", mergedRefund.ThamChieu);
        Assert.Equal(order1.MaDonHang, mergedRefund.MaDH);
        Assert.DoesNotContain(refundEntries, e => e.MaDH == order2.MaDonHang);
    }

    [SqlServerFact]
    public async Task TwoOrdersSameProduct_CreatedInSingleSaveChanges_CurrentBehavior_MergesIntoSingleLedgerRowOnFirstOrder()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var bagA = await env.AddProductAsync(stock: 10);
        var c1 = await env.AddCustomerAsync();
        var c2 = await env.AddCustomerAsync();

        int order1Id;
        int order2Id;
        await using (var ctx = env.NewContext())
        {
            var trackedBag = await ctx.TuiXachs.SingleAsync(x => x.maTui == bagA);
            var order1 = CreateNewOrder(c1, trackedBag, qty: 2);
            var order2 = CreateNewOrder(c2, trackedBag, qty: 3);

            ctx.DonHangs.Add(order1);
            ctx.DonHangs.Add(order2);
            trackedBag.soLuong -= 5;

            await ctx.SaveChangesAsync();
            order1Id = order1.maDH;
            order2Id = order2.maDH;
        }

        var finalStock = await env.StockAsync(bagA);
        Assert.Equal(5, finalStock);

        var entries = await LedgerForAsync(env, bagA);
        Assert.Equal(2, entries.Count);
        Assert.Equal(finalStock, entries.Sum(x => x.SoLuongThayDoi));
        Assert.Equal(finalStock, entries[^1].TonSau);

        var saleEntries = entries.Skip(1).ToList();
        Assert.Equal(-5, saleEntries.Sum(x => x.SoLuongThayDoi));
        Assert.All(saleEntries, e => Assert.Contains(e.MaDH, new int?[] { order1Id, order2Id }));

        var mergedSale = Assert.Single(saleEntries);
        Assert.Equal("Bán", mergedSale.Loai);
        Assert.Equal(-5, mergedSale.SoLuongThayDoi);
        Assert.Equal(5, mergedSale.TonSau);
        Assert.Equal("Đơn hàng", mergedSale.ThamChieu);
        Assert.Equal(order1Id, mergedSale.MaDH);
        Assert.DoesNotContain(saleEntries, e => e.MaDH == order2Id);
    }

    [SqlServerFact]
    public async Task TwoOrdersDistinctProducts_CreatedAndCancelledInSingleSaveChanges_AttachCorrectOrderPerProduct()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var bagA = await env.AddProductAsync(stock: 10);
        var bagB = await env.AddProductAsync(stock: 8);
        var c1 = await env.AddCustomerAsync();
        var c2 = await env.AddCustomerAsync();

        int order1Id;
        int order2Id;
        await using (var createCtx = env.NewContext())
        {
            var trackedA = await createCtx.TuiXachs.SingleAsync(x => x.maTui == bagA);
            var trackedB = await createCtx.TuiXachs.SingleAsync(x => x.maTui == bagB);
            var order1 = CreateNewOrder(c1, trackedA, qty: 2);
            var order2 = CreateNewOrder(c2, trackedB, qty: 3);

            createCtx.DonHangs.Add(order1);
            createCtx.DonHangs.Add(order2);
            trackedA.soLuong -= 2;
            trackedB.soLuong -= 3;

            await createCtx.SaveChangesAsync();
            order1Id = order1.maDH;
            order2Id = order2.maDH;
        }

        Assert.Equal(8, await env.StockAsync(bagA));
        Assert.Equal(5, await env.StockAsync(bagB));

        await using (var cancelCtx = env.NewContext())
        {
            var trackedOrders = await cancelCtx.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .ThenInclude(ct => ct.TuiXach)
                .Where(d => d.maDH == order1Id || d.maDH == order2Id)
                .OrderBy(d => d.maDH)
                .ToListAsync();

            foreach (var order in trackedOrders)
            {
                order.trangThai = OrderStatus.DaHuy;
                foreach (var item in order.ChiTietDonHangs)
                {
                    item.TuiXach!.soLuong += item.soLuong;
                }
            }

            await cancelCtx.SaveChangesAsync();
        }

        Assert.Equal(10, await env.StockAsync(bagA));
        Assert.Equal(8, await env.StockAsync(bagB));

        var entriesA = await LedgerForAsync(env, bagA);
        Assert.Equal(3, entriesA.Count);
        Assert.Equal(10, entriesA.Sum(x => x.SoLuongThayDoi));
        Assert.Equal(10, entriesA[^1].TonSau);
        Assert.Equal("Bán", entriesA[1].Loai);
        Assert.Equal(-2, entriesA[1].SoLuongThayDoi);
        Assert.Equal(8, entriesA[1].TonSau);
        Assert.Equal(order1Id, entriesA[1].MaDH);
        Assert.Equal("Đơn hàng", entriesA[1].ThamChieu);
        Assert.Equal("Hủy hoàn", entriesA[2].Loai);
        Assert.Equal(2, entriesA[2].SoLuongThayDoi);
        Assert.Equal(10, entriesA[2].TonSau);
        Assert.Equal(order1Id, entriesA[2].MaDH);
        Assert.Equal("Đơn hàng", entriesA[2].ThamChieu);
        Assert.DoesNotContain(entriesA, e => e.MaDH == order2Id);

        var entriesB = await LedgerForAsync(env, bagB);
        Assert.Equal(3, entriesB.Count);
        Assert.Equal(8, entriesB.Sum(x => x.SoLuongThayDoi));
        Assert.Equal(8, entriesB[^1].TonSau);
        Assert.Equal("Bán", entriesB[1].Loai);
        Assert.Equal(-3, entriesB[1].SoLuongThayDoi);
        Assert.Equal(5, entriesB[1].TonSau);
        Assert.Equal(order2Id, entriesB[1].MaDH);
        Assert.Equal("Đơn hàng", entriesB[1].ThamChieu);
        Assert.Equal("Hủy hoàn", entriesB[2].Loai);
        Assert.Equal(3, entriesB[2].SoLuongThayDoi);
        Assert.Equal(8, entriesB[2].TonSau);
        Assert.Equal(order2Id, entriesB[2].MaDH);
        Assert.Equal("Đơn hàng", entriesB[2].ThamChieu);
        Assert.DoesNotContain(entriesB, e => e.MaDH == order1Id);
    }
}
