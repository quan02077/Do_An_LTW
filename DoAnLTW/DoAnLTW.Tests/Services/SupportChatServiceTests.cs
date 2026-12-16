using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;

namespace DoAnLTW.Tests.Services;

public class SupportChatServiceTests
{
    [Fact]
    public async Task ListConversationsAsync_ReturnsSdtAndOrdersByNewestFirst()
    {
        await using var db = TestDbContextFactory.Create();

        var khOld = new KhachHang
        {
            maKH = 10,
            maTK = 10,
            hoTen = "Nguyễn Thị Lan",
            email = "lan@example.com",
            sdt = "0901234567"
        };
        var khNew = new KhachHang
        {
            maKH = 11,
            maTK = 11,
            hoTen = "Trần Minh Quân",
            email = "quan@example.com",
            sdt = "0988777666"
        };
        var khNoPhone = new KhachHang
        {
            maKH = 12,
            maTK = 12,
            hoTen = "Đặng Văn An",
            email = null,
            sdt = null
        };
        db.KhachHangs.AddRange(khOld, khNew, khNoPhone);

        var t1 = new DateTime(2026, 6, 15, 9, 0, 0);
        var t2 = new DateTime(2026, 6, 15, 10, 30, 0);
        var t3 = new DateTime(2026, 6, 15, 8, 15, 0);

        var cOld = new CuocTroChuyen { maKH = khOld.maKH, capNhatLuc = t1 };
        var cNew = new CuocTroChuyen { maKH = khNew.maKH, capNhatLuc = t2 };
        var cNoPhone = new CuocTroChuyen { maKH = khNoPhone.maKH, capNhatLuc = t3 };
        db.CuocTroChuyens.AddRange(cOld, cNew, cNoPhone);

        db.TinNhans.AddRange(
            new TinNhan { CuocTroChuyen = cOld, tuKhach = true, noiDung = "Shop ơi còn hàng không?", guiLuc = t1.AddMinutes(-5), daDoc = false },
            new TinNhan { CuocTroChuyen = cOld, tuKhach = true, noiDung = "Màu đen size M nhé", guiLuc = t1, daDoc = false },
            new TinNhan { CuocTroChuyen = cNew, tuKhach = true, noiDung = "Đơn mình giao chưa?", guiLuc = t2.AddMinutes(-2), daDoc = true },
            new TinNhan { CuocTroChuyen = cNew, tuKhach = false, maTKNhanVien = 1, noiDung = "Đơn đang giao hôm nay ạ", guiLuc = t2, daDoc = false },
            new TinNhan { CuocTroChuyen = cNoPhone, tuKhach = true, noiDung = "Chào shop", guiLuc = t3, daDoc = false }
        );
        await db.SaveChangesAsync();

        var service = new SupportChatService(db);
        var list = await service.ListConversationsAsync();

        Assert.Equal(3, list.Count);

        Assert.Equal(11, list[0].MaKh);
        Assert.Equal("Trần Minh Quân", list[0].TenKhach);
        Assert.Equal("quan@example.com", list[0].Email);
        Assert.Equal("0988777666", list[0].Sdt);
        Assert.Equal("Đơn đang giao hôm nay ạ", list[0].TinCuoi);
        Assert.False(list[0].TinCuoiTuKhach);
        Assert.Equal(t2, list[0].CapNhatLuc);
        Assert.Equal(0, list[0].ChuaDoc);

        Assert.Equal(10, list[1].MaKh);
        Assert.Equal("Nguyễn Thị Lan", list[1].TenKhach);
        Assert.Equal("lan@example.com", list[1].Email);
        Assert.Equal("0901234567", list[1].Sdt);
        Assert.Equal("Màu đen size M nhé", list[1].TinCuoi);
        Assert.True(list[1].TinCuoiTuKhach);
        Assert.Equal(t1, list[1].CapNhatLuc);
        Assert.Equal(2, list[1].ChuaDoc);

        Assert.Equal(12, list[2].MaKh);
        Assert.Equal("Đặng Văn An", list[2].TenKhach);
        Assert.Null(list[2].Email);
        Assert.Null(list[2].Sdt);
        Assert.Equal(t3, list[2].CapNhatLuc);
        Assert.Equal(1, list[2].ChuaDoc);
    }
}
