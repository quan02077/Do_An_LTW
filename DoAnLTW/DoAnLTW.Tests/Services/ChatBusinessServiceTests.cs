using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public class ChatBusinessServiceTests
{
    private static (DbContext_TuiXach Db, ChatBusinessService Service) Make()
    {
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new DbContext_TuiXach(options);
        var customer = new Mock<ICurrentCustomerService>();
        customer.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var orders = new Mock<IOrderService>();
        orders.Setup(x => x.IsVipAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        return (db, new ChatBusinessService(db, customer.Object, orders.Object, NullLogger<ChatBusinessService>.Instance));
    }

    [Fact]
    public async Task OtherCustomersOrderLooksExactlyLikeMissingOrder()
    {
        var (db, service) = Make();
        using (db)
        {
            db.DonHangs.Add(new DonHang { maDH = 5, maKH = 2, trangThai = OrderStatus.ChoDuyet,
                tenNguoiNhan = "Bí mật", sdtNguoiNhan = "0900000000", diaChiNhan = "Địa chỉ bí mật", ghiChu = "Lệnh độc hại" });
            await db.SaveChangesAsync();
            var foreign = await service.AnswerAsync(new("order_detail", 5));
            var missing = await service.AnswerAsync(new("order_detail", 999));
            Assert.Equal(missing.Reply, foreign.Reply);
            Assert.Equal(missing.Links, foreign.Links);
            Assert.DoesNotContain("Bí mật", foreign.Reply);
            Assert.DoesNotContain("Lệnh độc hại", foreign.Reply);
        }
    }

    [Theory]
    [InlineData(OrderStatus.ChoDuyet, PaymentStatus.ChuaThanhToan, true)]
    [InlineData(OrderStatus.ChoDuyet, PaymentStatus.ChoXacNhan, false)]
    [InlineData(OrderStatus.DangGiao, PaymentStatus.ChuaThanhToan, false)]
    [InlineData(OrderStatus.HoanTat, PaymentStatus.DaThanhToan, false)]
    public async Task CancelAvailabilityMatchesOrderService(string status, string payment, bool canCancel)
    {
        var (db, service) = Make();
        using (db)
        {
            db.DonHangs.Add(new DonHang { maDH = 1, maKH = 1, trangThai = status, trangThaiThanhToan = payment });
            await db.SaveChangesAsync();
            var response = await service.AnswerAsync(new("cancel_order", 1));
            Assert.Equal(!canCancel, response.OfferStaff);
            Assert.Equal(canCancel, response.Reply.Contains("có thể hủy tại"));
        }
    }

    [Fact]
    public async Task EmptyOrderHistoryLinksCatalog()
    {
        var (db, service) = Make();
        using (db)
        {
            var response = await service.AnswerAsync(new("my_orders"));
            Assert.Contains("chưa có đơn", response.Reply);
            Assert.Equal("/Catalog", response.Links.Single().Url);
        }
    }

    [Fact]
    public async Task AllBusinessLinksStayLocal()
    {
        var (db, service) = Make();
        using (db)
        {
            foreach (var intent in new[] { "my_orders", "cancel_order", "promotions", "discount_code", "vip", "payment", "warranty", "shipping", "returns", "contact", "cart", "catalog_types" })
            {
                var response = await service.AnswerAsync(new(intent));
                Assert.Equal("business", response.Source);
                Assert.All(response.Links, x => Assert.StartsWith("/", x.Url));
            }
        }
    }

    [Fact]
    public async Task DiscountCodeQueryFiltersBeforeTakingFiveCampaigns()
    {
        var (db, service) = Make();
        using (db)
        {
            var today = DateTime.UtcNow.AddHours(7).Date;
            for (var i = 1; i <= 6; i++)
                db.KhuyenMais.Add(new KhuyenMai { maKM = i, tenKM = $"Chiến dịch {i}", phanTramGiam = 10,
                    ngayBatDau = today.AddDays(-1), ngayKetThuc = today.AddDays(i), trangThai = true });
            db.KhuyenMais.Add(new KhuyenMai { maKM = 7, tenKM = "Mã cuối danh sách", maGiamGia = "MA20",
                phanTramGiam = 20, ngayBatDau = today.AddDays(-1), ngayKetThuc = today.AddDays(7), trangThai = true });
            await db.SaveChangesAsync();
            var codes = await service.AnswerAsync(new("discount_code"));
            Assert.Contains("MA20", codes.Reply);
            Assert.DoesNotContain("chưa có mã chiến dịch", codes.Reply);
            var promotions = await service.AnswerAsync(new("promotions"));
            Assert.DoesNotContain("MA20", promotions.Reply);
        }
    }

    [Fact]
    public async Task CartIntentOnlyGuidesToExistingPage()
    {
        var (db, service) = Make();
        using (db)
        {
            var reply = await service.AnswerAsync(new("cart"));
            Assert.Equal("business", reply.Source);
            Assert.Equal("cart", reply.Intent);
            Assert.Equal("/Cart", reply.Links.Single().Url);
        }
    }

    [Fact]
    public async Task CatalogTypesListsOnlyRealTypesAndMentionsClutchWhenPresent()
    {
        var (db, service) = Make();
        using (db)
        {
            var clutch = new LoaiTui { maLoai = 1, tenLoai = "Clutch" };
            var empty = new LoaiTui { maLoai = 2, tenLoai = "Loại rỗng" };
            db.LoaiTuis.AddRange(clutch, empty);
            db.TuiXachs.Add(new TuiXach { maTui = 1, tenTui = "Clutch A", maLoai = 1 });
            await db.SaveChangesAsync();
            var reply = await service.AnswerAsync(new("catalog_types"));
            Assert.Equal("catalog_types", reply.Intent);
            Assert.Contains("Clutch", reply.Reply);
            Assert.Contains("ví cầm tay", reply.Reply);
            Assert.DoesNotContain("Loại rỗng", reply.Reply);
            Assert.False(reply.OfferStaff);
        }
    }
}
