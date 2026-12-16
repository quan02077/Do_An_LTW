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
    private static (DbContext_TuiXach Db, ChatBusinessService Service) Make(TimeProvider? timeProvider = null)
    {
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new DbContext_TuiXach(options);
        var customer = new Mock<ICurrentCustomerService>();
        customer.Setup(x => x.GetCustomerIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var orders = new Mock<IOrderService>();
        orders.Setup(x => x.IsVipAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var service = timeProvider is null
            ? new ChatBusinessService(db, customer.Object, orders.Object, NullLogger<ChatBusinessService>.Instance)
            : new ChatBusinessService(db, customer.Object, orders.Object, NullLogger<ChatBusinessService>.Instance, timeProvider);
        return (db, service);
    }

    [Fact]
    public async Task CustomDesignQuestionSaysStoreDoesNotOfferIt()
    {
        var (db, service) = Make();
        using (db)
        {
            var answer = await service.AnswerAsync(new("custom_design"));
            Assert.Contains("không nhận thiết kế riêng", answer.Reply);
        }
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
            Assert.Equal("/Orders/History", foreign.Links.Single().Url);
            Assert.Equal("Đơn hàng của tôi", foreign.Links.Single().Label);
            Assert.Contains("đăng nhập", foreign.Reply);
            Assert.DoesNotContain("/OrderTracking", foreign.Reply);
            Assert.DoesNotContain("Tra cứu đơn hàng", foreign.Reply);
            Assert.DoesNotContain("Bí mật", foreign.Reply);
            Assert.DoesNotContain("0900000000", foreign.Reply);
            Assert.DoesNotContain("Địa chỉ bí mật", foreign.Reply);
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

    [Fact]
    public async Task PromotionsAndDiscountCodesFilterByInjectedVietnamDate()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 3, 0, 0, TimeSpan.Zero));
        var (db, service) = Make(clock);
        using (db)
        {
            db.KhuyenMais.AddRange(
                new KhuyenMai { maKM = 1, tenKM = "Sale hôm qua", maGiamGia = "CU10", phanTramGiam = 10,
                    ngayBatDau = new DateTime(2026, 6, 1), ngayKetThuc = new DateTime(2026, 6, 14), trangThai = true },
                new KhuyenMai { maKM = 2, tenKM = "Sale hôm nay", maGiamGia = "NAY15", phanTramGiam = 15,
                    ngayBatDau = new DateTime(2026, 6, 10), ngayKetThuc = new DateTime(2026, 6, 20), trangThai = true },
                new KhuyenMai { maKM = 3, tenKM = "Sale ngày mai", maGiamGia = "MAI20", phanTramGiam = 20,
                    ngayBatDau = new DateTime(2026, 6, 16), ngayKetThuc = new DateTime(2026, 6, 30), trangThai = true });
            await db.SaveChangesAsync();

            var promoRoute = ChatBusinessRouter.Route("khuyến mãi đang chạy", []);
            Assert.NotNull(promoRoute);
            Assert.Equal("promotions", promoRoute.Intent);
            var promos = await service.AnswerAsync(promoRoute);
            Assert.Contains("Sale hôm nay", promos.Reply);
            Assert.Contains("NAY15", promos.Reply);
            Assert.DoesNotContain("Sale hôm qua", promos.Reply);
            Assert.DoesNotContain("CU10", promos.Reply);
            Assert.DoesNotContain("Sale ngày mai", promos.Reply);
            Assert.DoesNotContain("MAI20", promos.Reply);

            var codeRoute = ChatBusinessRouter.Route("mã giảm giá", []);
            Assert.NotNull(codeRoute);
            Assert.Equal("discount_code", codeRoute.Intent);
            var codes = await service.AnswerAsync(codeRoute);
            Assert.Contains("NAY15", codes.Reply);
            Assert.DoesNotContain("CU10", codes.Reply);
            Assert.DoesNotContain("MAI20", codes.Reply);
        }
    }

    [Fact]
    public async Task PromotionsAndDiscountCodesRespectVietnamMidnightBoundaryWhenUtcDiffers()
    {
        var at2359Vn = new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 16, 59, 0, TimeSpan.Zero));
        var (dbBefore, serviceBefore) = Make(at2359Vn);
        using (dbBefore)
        {
            dbBefore.KhuyenMais.AddRange(
                new KhuyenMai { maKM = 1, tenKM = "Sale ngày 15", maGiamGia = "NGAY15", phanTramGiam = 15,
                    ngayBatDau = new DateTime(2026, 6, 15), ngayKetThuc = new DateTime(2026, 6, 15), trangThai = true },
                new KhuyenMai { maKM = 2, tenKM = "Sale ngày 16", maGiamGia = "NGAY16", phanTramGiam = 16,
                    ngayBatDau = new DateTime(2026, 6, 16), ngayKetThuc = new DateTime(2026, 6, 16), trangThai = true });
            await dbBefore.SaveChangesAsync();

            var promos = await serviceBefore.AnswerAsync(ChatBusinessRouter.Route("khuyến mãi đang chạy", [])!);
            Assert.Contains("Sale ngày 15", promos.Reply);
            Assert.DoesNotContain("Sale ngày 16", promos.Reply);

            var codes = await serviceBefore.AnswerAsync(ChatBusinessRouter.Route("mã giảm giá", [])!);
            Assert.Contains("NGAY15", codes.Reply);
            Assert.DoesNotContain("NGAY16", codes.Reply);
        }

        var at0000Vn = new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 17, 0, 0, TimeSpan.Zero));
        var (dbAfter, serviceAfter) = Make(at0000Vn);
        using (dbAfter)
        {
            dbAfter.KhuyenMais.AddRange(
                new KhuyenMai { maKM = 1, tenKM = "Sale ngày 15", maGiamGia = "NGAY15", phanTramGiam = 15,
                    ngayBatDau = new DateTime(2026, 6, 15), ngayKetThuc = new DateTime(2026, 6, 15), trangThai = true },
                new KhuyenMai { maKM = 2, tenKM = "Sale ngày 16", maGiamGia = "NGAY16", phanTramGiam = 16,
                    ngayBatDau = new DateTime(2026, 6, 16), ngayKetThuc = new DateTime(2026, 6, 16), trangThai = true });
            await dbAfter.SaveChangesAsync();

            var promos = await serviceAfter.AnswerAsync(ChatBusinessRouter.Route("khuyến mãi đang chạy", [])!);
            Assert.Contains("Sale ngày 16", promos.Reply);
            Assert.DoesNotContain("Sale ngày 15", promos.Reply);

            var codes = await serviceAfter.AnswerAsync(ChatBusinessRouter.Route("mã giảm giá", [])!);
            Assert.Contains("NGAY16", codes.Reply);
            Assert.DoesNotContain("NGAY15", codes.Reply);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
