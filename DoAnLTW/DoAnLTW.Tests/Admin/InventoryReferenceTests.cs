using DoAnLTW.Areas.Admin.Controllers;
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
        Assert.Equal(expected, InventoryController.FormatReference(row));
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

        var result = Assert.IsType<FileContentResult>(await new InventoryController(db).Export(null, null, null, null));
        var csv = Encoding.UTF8.GetString(result.FileContents);

        Assert.Contains("DH07", csv);
        Assert.Contains("17/12/2026 00:30", csv); // 17:30 UTC = 00:30 ngày hôm sau theo giờ Việt Nam
    }
}
