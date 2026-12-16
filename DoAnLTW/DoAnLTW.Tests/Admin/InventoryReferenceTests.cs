using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using System.Text;
using DoAnLTW.Models;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Tests.Admin;

public class InventoryReferenceTests
{
    [Theory]
    [InlineData(null, "Migration AddStockLedgerAndReceipts", "Tồn đầu kỳ (khởi tạo sổ kho)")]
    [InlineData(null, "Phiếu NHAP-123", "NHAP-123")]
    [InlineData(null, "Điều chỉnh tay", "Điều chỉnh tay")]
    [InlineData(5, "Migration AddStockLedgerAndReceipts", "DH05")]
    public void FormatReference_UsesBusinessReference(int? orderId, string reference, string expected)
    {
        var row = new LichSuTonKho { MaDH = orderId, ThamChieu = reference };
        Assert.Equal(expected, InventoryReference.Format(row));
    }

    [Fact]
    public async Task HistoryAndCsvShareFiltersButCsvIncludesAllPages()
    {
        using var db = TestDbContextFactory.Create();
        db.TuiXachs.AddRange(new TuiXach { maTui = 1, tenTui = "Túi A" }, new TuiXach { maTui = 2, tenTui = "Túi B" });
        await db.SaveChangesAsync();
        var start = new DateTime(2026, 12, 12, 17, 0, 0, DateTimeKind.Utc);
        var day = new DateTime(2026, 12, 13);
        db.LichSuTonKhos.AddRange(Enumerable.Range(1, 31).Select(i =>
            new LichSuTonKho { MaTui = 1, Loai = "Nhập", TaoLuc = start, ThamChieu = $"NHAP-{i:D2}" }));
        db.LichSuTonKhos.AddRange(
            new LichSuTonKho { MaTui = 2, Loai = "Nhập", TaoLuc = start },
            new LichSuTonKho { MaTui = 1, Loai = "Bán", TaoLuc = start },
            new LichSuTonKho { MaTui = 1, Loai = "Nhập", TaoLuc = start.AddDays(1) });
        await db.SaveChangesAsync();

        var service = new InventoryService(db);
        var history = await service.GetHistoryAsync(1, "Nhập", day, day, 2);
        Assert.Equal(31, history.Total);
        Assert.Equal(2, history.Page);
        Assert.Equal("NHAP-01", Assert.Single(history.Rows).ThamChieu);

        var csv = Encoding.UTF8.GetString(await service.ExportCsvAsync(1, "Nhập", day, day));
        Assert.Equal(32, csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.Contains("NHAP-01", csv);
        Assert.Contains("NHAP-31", csv);
    }

    [Fact]
    public async Task Export_UsesFixedVietnamTimeAndOrderCode()
    {
        using var db = TestDbContextFactory.Create();
        var product = new TuiXach { tenTui = "Túi CSV", donGia = 1, soLuong = 1, maLoai = 1, maThuongHieu = 1 };
        db.TuiXachs.Add(product);
        db.SaveChanges();
        db.LichSuTonKhos.Add(new LichSuTonKho
        {
            MaTui = product.maTui, MaDH = 7, Loai = "Xuat", SoLuongThayDoi = -1, TonSau = 0,
            ThamChieu = "Migration X", TaoLuc = new DateTime(2026, 12, 16, 17, 30, 0, DateTimeKind.Utc)
        });
        db.SaveChanges();

        var result = Assert.IsType<FileContentResult>(await new InventoryController(new InventoryService(db)).Export(null, null, null, null));
        var csv = Encoding.UTF8.GetString(result.FileContents);

        Assert.Contains("DH07", csv);
        Assert.Contains("17/12/2026 00:30", csv); // 17:30 UTC = 00:30 ngày hôm sau theo giờ Việt Nam
    }
}
