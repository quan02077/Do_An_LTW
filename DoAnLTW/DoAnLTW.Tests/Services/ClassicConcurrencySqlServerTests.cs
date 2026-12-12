using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace DoAnLTW.Tests.Services;

/// <summary>
/// R3/R6/R7: năm lỗi đồng thời cổ điển (lost update, dirty read, non-repeatable read, phantom, deadlock) và giao tác
/// có rollback, chứng minh trên SQL Server thật (cần BASAU_TEST_SQLSERVER_MASTER).
/// </summary>
public class ClassicConcurrencySqlServerTests
{
    private const int Rounds = 20;

    private static ProductService ProductSvc(DoAnLTW.Data.DbContext_TuiXach ctx)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(x => x.WebRootPath).Returns(Path.GetTempPath());
        return new ProductService(ctx, env.Object);
    }

    private static async Task<ProductFormViewModel> OpenFormAsync(SqlServerRaceDb env, int maTui)
    {
        await using var ctx = env.NewContext();
        return (await ProductSvc(ctx).GetByIdAsync(maTui))!;
    }

    private static async Task<ServiceResult> SaveFormAsync(SqlServerRaceDb env, int maTui, ProductFormViewModel form)
    {
        await using var ctx = env.NewContext();
        return await ProductSvc(ctx).UpdateAsync(maTui, form);
    }

    // ---------- R3: Admin sửa sản phẩm không ghi đè số trừ kho ----------

    [SqlServerFact]
    public async Task AdminSavesStaleForm_AfterOrderDeductedStock_IsRejected_StockUntouched()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < 5; round++)
        {
            var product = await env.AddProductAsync(stock: 10);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 3);

            var form = await OpenFormAsync(env, product);          // Admin mở form (đọc RowVersion)
            Assert.False(string.IsNullOrEmpty(form.RowVersion));
            Assert.NotNull((await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order);   // đơn trừ kho
            form.TenTui = "Tên mới";

            var result = await SaveFormAsync(env, product, form);

            Assert.False(result.Success);
            Assert.Contains("vừa được thay đổi bởi người khác", result.Error);
            Assert.Equal(7, await env.StockAsync(product));
            await using var ctx = env.NewContext();
            Assert.NotEqual("Tên mới", (await ctx.TuiXachs.SingleAsync(x => x.maTui == product)).tenTui);
        }
    }

    [SqlServerFact]
    public async Task AdminEditsNameAndPrice_WithFreshForm_Saves()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 10);
        var form = await OpenFormAsync(env, product);
        form.TenTui = "Túi đổi tên";
        form.DonGia = 123_000;

        Assert.True((await SaveFormAsync(env, product, form)).Success);

        // lần mở tiếp theo lại lưu được (RowVersion mới)
        var again = await OpenFormAsync(env, product);
        again.DonGia = 124_000;
        Assert.True((await SaveFormAsync(env, product, again)).Success);
        await using var ctx = env.NewContext();
        var saved = await ctx.TuiXachs.SingleAsync(x => x.maTui == product);
        Assert.Equal("Túi đổi tên", saved.tenTui);
        Assert.Equal(124_000m, saved.donGia);
        Assert.Equal(10, saved.soLuong);
    }

    [SqlServerFact]
    public async Task AdminSaveRacingCheckout_NeverLosesTheDeduction()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 10);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 4);
            var form = await OpenFormAsync(env, product);
            form.DonGia = 777_000;

            var results = await SqlServerRaceDb.RaceAsync<Exception?>(
                async () => (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Error,
                async () => { var r = await SaveFormAsync(env, product, form); return r.Success ? null : new InvalidOperationException(r.Error); });

            Assert.Null(results[0]);                              // đơn luôn thành công
            Assert.Equal(6, await env.StockAsync(product));       // trừ kho không bao giờ bị ghi đè
        }
    }

    // ---------- R7.1 Lost update ----------

    [SqlServerFact]
    public async Task LostUpdate_TwoBuyersOfDifferentQuantities_StockIsExactlyDecremented()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 50);
            var a = await env.AddCustomerAsync();
            var b = await env.AddCustomerAsync();
            await env.AddToCartAsync(a, product, 10);
            await env.AddToCartAsync(b, product, 20);

            var results = await SqlServerRaceDb.RaceAsync(
                () => env.CheckoutAsync(a, SqlServerRaceDb.Request([product])),
                () => env.CheckoutAsync(b, SqlServerRaceDb.Request([product])));

            Assert.All(results, r => Assert.NotNull(r.Order));
            Assert.Equal(20, await env.StockAsync(product));      // 50 - 10 - 20, không mất cập nhật nào
        }
    }

    // ---------- R7.2 Dirty read ----------

    [SqlServerFact]
    public async Task DirtyRead_UncommittedStockChangeIsInvisible_AndRollbackLeavesOriginal()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 8);

        await using var writer = env.NewContext();
        await using var tx = await writer.Database.BeginTransactionAsync();
        await writer.Database.ExecuteSqlInterpolatedAsync($"UPDATE TuiXachs SET soLuong = 1 WHERE maTui = {product}");

        // người đọc mặc định READ COMMITTED: hoặc bị chặn chờ (timeout), hoặc đọc số đã commit; KHÔNG bao giờ thấy 1.
        await using var reader = env.NewContext();
        await reader.Database.ExecuteSqlRawAsync("SET LOCK_TIMEOUT 500");
        int? seen = null;
        try { seen = await reader.TuiXachs.AsNoTracking().Where(x => x.maTui == product).Select(x => x.soLuong).SingleAsync(); }
        catch (Exception e) when (ConcurrencyGuard.IsTransient(e)) { /* bị chặn thay vì đọc rác */ }
        Assert.NotEqual(1, seen);

        await tx.RollbackAsync();
        Assert.Equal(8, await env.StockAsync(product));
    }

    [Fact]
    public void DirtyRead_NoNolockOrReadUncommittedAnywhereInApplicationCode()
    {
        var root = AppSourceRoot();
        var offenders = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".cs") || f.EndsWith(".cshtml") || f.EndsWith(".sql")) &&
                        !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                        !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                        !f.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}"))
            .Where(f =>
            {
                var text = File.ReadAllText(f);
                return text.Contains("NOLOCK", StringComparison.OrdinalIgnoreCase) ||
                       text.Contains("READ UNCOMMITTED", StringComparison.OrdinalIgnoreCase) ||
                       text.Contains("IsolationLevel.ReadUncommitted");
            }).ToList();
        Assert.Empty(offenders);
    }

    private static string AppSourceRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "DoAnLTW", "DoAnLTW.csproj");
            if (File.Exists(candidate)) return Path.GetDirectoryName(candidate)!;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục mã nguồn ứng dụng.");
    }

    // ---------- R7.3 Non-repeatable read / R6.2 giá đổi ----------

    [SqlServerFact]
    public async Task PriceChangesBetweenCheckoutPageAndSubmit_OrderIsNotPlaced_ThenConfirmedWithNewPrice()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 5, price: 500_000);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, product, 2);
        var request = SqlServerRaceDb.Request([product]);
        request.KhoaDatHang = Guid.NewGuid();
        request.TongTamTinhDaXem = 1_000_000;              // khách đang thấy 2 × 500.000
        request.DaXemUuDaiVip = false;

        await using (var ctx = env.NewContext())
            await ctx.TuiXachs.Where(x => x.maTui == product).ExecuteUpdateAsync(s => s.SetProperty(x => x.donGia, 600_000m));

        var stale = await env.CheckoutAsync(customer, request);
        var changed = Assert.IsType<PriceChangedException>(stale.Error);
        Assert.Contains("Giá đã thay đổi", changed.Message);
        Assert.Equal(5, await env.StockAsync(product));    // chưa đặt, chưa trừ kho
        await using (var ctx = env.NewContext())
        {
            Assert.Empty(await ctx.DonHangs.ToListAsync());
            Assert.Equal(1, await ctx.ChiTietGioHangs.CountAsync(x => x.maTui == product));   // giỏ còn nguyên
        }

        request.TongTamTinhDaXem = 1_200_000;              // khách xem số mới rồi xác nhận
        var ok = await env.CheckoutAsync(customer, request);
        Assert.Equal(1_200_000m, ok.Order!.TongTien);
    }

    [SqlServerFact]
    public async Task VipRemovedBetweenPageAndSubmit_IsDetected()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 5, price: 500_000);
        var customer = await env.AddCustomerAsync(vip: true);
        await env.AddToCartAsync(customer, product);
        var request = SqlServerRaceDb.Request([product]);
        request.TongTamTinhDaXem = 500_000;
        request.DaXemUuDaiVip = true;
        await using (var ctx = env.NewContext())
            await ctx.KhachHangs.Where(x => x.maKH == customer).ExecuteUpdateAsync(s => s.SetProperty(x => x.isVip, false));

        Assert.IsType<PriceChangedException>((await env.CheckoutAsync(customer, request)).Error);
    }

    [SqlServerFact]
    public async Task PriceUpdateRacingCheckout_OrderLineIsInternallyConsistent()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 5, price: 500_000);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 3);

            var results = await SqlServerRaceDb.RaceAsync(
                async () => (await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product]))).Order,
                async () =>
                {
                    await using var ctx = env.NewContext();
                    await ctx.TuiXachs.Where(x => x.maTui == product).ExecuteUpdateAsync(s => s.SetProperty(x => x.donGia, 900_000m));
                    return (OrderViewModel?)null;
                });

            var order = Assert.IsType<OrderViewModel>(results[0]);
            var line = Assert.Single(order.Items);
            Assert.Contains(line.DonGia, new[] { 500_000m, 900_000m });   // một giá duy nhất, không lẫn hai giá
            Assert.Equal(line.DonGia * 3, line.ThanhTien);
            Assert.Equal(line.ThanhTien, order.TongTien);
        }
    }

    // ---------- R6.3 Idempotency ----------

    [SqlServerFact]
    public async Task SameCheckoutKeySubmittedTwiceInParallel_CreatesOneOrder_AndNotifiesOnce()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 9);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product, 2);
            var key = Guid.NewGuid();
            env.Notifications.Invocations.Clear();

            var results = await SqlServerRaceDb.RaceAsync(
                () => env.CheckoutAsync(customer, WithKey(product, key)),
                () => env.CheckoutAsync(customer, WithKey(product, key)));

            Assert.All(results, r => { Assert.Null(r.Error); Assert.NotNull(r.Order); });
            Assert.Equal(results[0].Order!.MaDonHang, results[1].Order!.MaDonHang);
            Assert.Equal(7, await env.StockAsync(product));
            env.Notifications.Verify(n => n.NotifyOrderCreatedAsync(It.IsAny<OrderNotification>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        CheckoutViewModel WithKey(int p, Guid k) { var r = SqlServerRaceDb.Request([p]); r.KhoaDatHang = k; return r; }
    }

    [SqlServerFact]
    public async Task CheckoutKey_TwoDifferentCustomers_NoIdor_SequentialAndConcurrent()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();

        var pSeq = await env.AddProductAsync(stock: 5);
        var owner = await env.AddCustomerAsync();
        var attacker = await env.AddCustomerAsync();
        await env.AddToCartAsync(owner, pSeq);
        await env.AddToCartAsync(attacker, pSeq);
        var stolenKey = Guid.NewGuid();

        var ownerReq = SqlServerRaceDb.Request([pSeq]); ownerReq.KhoaDatHang = stolenKey;
        var attackerReq = SqlServerRaceDb.Request([pSeq]); attackerReq.KhoaDatHang = stolenKey;

        var first = await env.CheckoutAsync(owner, ownerReq);
        Assert.NotNull(first.Order);
        var stolen = await env.CheckoutAsync(attacker, attackerReq);
        Assert.Null(stolen.Order);
        Assert.IsType<InvalidOperationException>(stolen.Error);
        Assert.Contains("Phiên đặt hàng không hợp lệ", stolen.Error!.Message);
        Assert.Equal(4, await env.StockAsync(pSeq));

        for (var round = 0; round < 10; round++)
        {
            var p = await env.AddProductAsync(stock: 5);
            var a = await env.AddCustomerAsync();
            var b = await env.AddCustomerAsync();
            await env.AddToCartAsync(a, p);
            await env.AddToCartAsync(b, p);
            var sharedKey = Guid.NewGuid();

            CheckoutViewModel Req(int prod) { var r = SqlServerRaceDb.Request([prod]); r.KhoaDatHang = sharedKey; return r; }
            var results = await SqlServerRaceDb.RaceAsync(
                () => env.CheckoutAsync(a, Req(p)),
                () => env.CheckoutAsync(b, Req(p)));

            Assert.Single(results, r => r.Order is not null);
            var loser = Assert.Single(results, r => r.Order is null).Error;
            Assert.IsType<InvalidOperationException>(loser);
            Assert.Contains("Phiên đặt hàng không hợp lệ", loser!.Message);
            Assert.Equal(4, await env.StockAsync(p));
        }
    }

    [SqlServerFact]
    public async Task CheckoutKey_EmptyGuid_DoesNotCollideBetweenOrders()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var product = await env.AddProductAsync(stock: 5);
        var a = await env.AddCustomerAsync();
        var b = await env.AddCustomerAsync();
        await env.AddToCartAsync(a, product);
        await env.AddToCartAsync(b, product);

        var r1 = SqlServerRaceDb.Request([product]); r1.KhoaDatHang = Guid.Empty;
        var r2 = SqlServerRaceDb.Request([product]); r2.KhoaDatHang = Guid.Empty;

        var first = await env.CheckoutAsync(a, r1);
        var second = await env.CheckoutAsync(b, r2);

        Assert.NotNull(first.Order);
        Assert.NotNull(second.Order);
        Assert.NotEqual(first.Order!.MaDonHang, second.Order!.MaDonHang);
        Assert.Null((await env.OrderAsync(first.Order.MaDonHang)).khoaDatHang);
        Assert.Null((await env.OrderAsync(second.Order.MaDonHang)).khoaDatHang);
    }

    // ---------- R7.4 Phantom ----------

    [SqlServerFact]
    public async Task Phantom_TwoRegistrationsWithSameUsernameOrEmail_ExactlyOneWins()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var user = $"nguoidung{round}";
            var email = $"mail{round}@example.com";
            async Task<ServiceResult<TaiKhoan>> Register(string u, string e)
            {
                await using var ctx = env.NewContext();
                var svc = new AccountService(ctx, new PasswordService(), Mock.Of<IEmailService>(), new MemoryCache(new MemoryCacheOptions()));
                return await svc.RegisterAsync(new RegisterViewModel
                {
                    TenDangNhap = u, HoTen = "Người dùng", Email = e, SoDienThoai = "0901234567", MatKhau = "Matkhau123", XacNhanMatKhau = "Matkhau123"
                });
            }

            var sameUser = await SqlServerRaceDb.RaceAsync(() => Register(user, $"a{round}@example.com"), () => Register(user.ToUpperInvariant(), $"b{round}@example.com"));
            Assert.Single(sameUser, r => r.Success);
            Assert.Contains("đã được sử dụng", Assert.Single(sameUser, r => !r.Success).Error);

            var sameEmail = await SqlServerRaceDb.RaceAsync(() => Register($"x{round}", email), () => Register($"y{round}", email.ToUpperInvariant()));
            Assert.Single(sameEmail, r => r.Success);
            Assert.Contains("email", Assert.Single(sameEmail, r => !r.Success).Error!, StringComparison.OrdinalIgnoreCase);
        }
    }

    // ---------- R7.5 Deadlock ----------

    [SqlServerFact]
    public async Task Deadlock_OppositeProductOrder_NoServerErrors_StockConserved()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var p1 = await env.AddProductAsync(stock: 10);
            var p2 = await env.AddProductAsync(stock: 10);
            var a = await env.AddCustomerAsync();
            var b = await env.AddCustomerAsync();
            await env.AddToCartAsync(a, p1); await env.AddToCartAsync(a, p2);
            await env.AddToCartAsync(b, p2); await env.AddToCartAsync(b, p1);

            var results = await SqlServerRaceDb.RaceAsync(
                () => env.CheckoutAsync(a, SqlServerRaceDb.Request([p1, p2])),
                () => env.CheckoutAsync(b, SqlServerRaceDb.Request([p2, p1])));

            Assert.All(results, r => { Assert.Null(r.Error); Assert.NotNull(r.Order); });
            Assert.Equal(8, await env.StockAsync(p1));
            Assert.Equal(8, await env.StockAsync(p2));
        }
    }

    [SqlServerFact]
    public async Task AppLock_WhenHeldByAnotherTransaction_TimesOutAndThrowsInsteadOfBypassing()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        await using var holder = env.NewContext();
        await using var holderTx = await holder.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await ConcurrencyGuard.AppLockAsync(holder, "basau:test:lock", CancellationToken.None, lockTimeoutMs: 1000);

        await using var waiter = env.NewContext();
        var calls = 0;
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ConcurrencyGuard.RunSerializableAsync(waiter, async () =>
            {
                calls++;
                await ConcurrencyGuard.AppLockAsync(waiter, "basau:test:lock", CancellationToken.None, lockTimeoutMs: 50);
            }, "Khóa đang bận", _ => Task.CompletedTask));

        Assert.Equal(ConcurrencyGuard.MaxAttempts, calls);
        Assert.Equal("Khóa đang bận", ex.Message);
        var inner = Assert.IsType<AppLockException>(ex.InnerException);
        Assert.Equal(-1, inner.ReturnCode);

        await holderTx.RollbackAsync();
    }

    [SqlServerFact]
    public async Task RunSerializable_RejectsNestedTransactionWithoutRetry()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        await using var ctx = env.NewContext();
        await using var outer = await ctx.Database.BeginTransactionAsync();
        var calls = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ConcurrencyGuard.RunSerializableAsync(ctx, () => { calls++; return Task.CompletedTask; }, "busy", _ => Task.CompletedTask));

        Assert.Equal(0, calls);
        await outer.RollbackAsync();
    }

    [SqlServerFact]
    public async Task CheckoutSelectedItem_DoesNotBumpRowVersionOfUnselectedCartItem()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var bought = await env.AddProductAsync(stock: 5);
        var untouched = await env.AddProductAsync(stock: 5);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, bought, 1);
        await env.AddToCartAsync(customer, untouched, 1);

        var adminForm = await OpenFormAsync(env, untouched);
        adminForm.TenTui = "Túi không đặt vẫn lưu được";

        var checkout = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([bought]));
        Assert.Null(checkout.Error);

        var save = await SaveFormAsync(env, untouched, adminForm);
        Assert.True(save.Success, save.Error);
    }

    // ---------- R7.6 Rollback toàn bộ ----------

    [SqlServerFact]
    public async Task InsufficientStockOnSecondLine_RollsBackEverything()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var plenty = await env.AddProductAsync(stock: 5);
        var scarce = await env.AddProductAsync(stock: 1);
        var customer = await env.AddCustomerAsync(birthday: new DateTime(1995, DateTime.UtcNow.AddHours(7).Month, 1));
        await env.AddToCartAsync(customer, plenty, 2);
        await env.AddToCartAsync(customer, scarce, 1);
        await using (var ctx = env.NewContext())
            await ctx.TuiXachs.Where(x => x.maTui == scarce).ExecuteUpdateAsync(s => s.SetProperty(x => x.soLuong, 0));   // người khác mua hết

        var result = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([plenty, scarce], code: BirthdayOffer.Code));

        Assert.IsType<InvalidOperationException>(result.Error);
        Assert.Contains("hết hàng", result.Error!.Message);
        await AssertNothingChangedAsync(env, customer, plenty, 5, cartLines: 2);
    }

    [SqlServerFact]
    public async Task DatabaseErrorMidTransaction_RollsBackOrderStockCodeAndKeepsCart()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        // thành tiền vượt decimal(15,2): SaveChanges của đơn thất bại ở CSDL sau khi đã dựng đơn, chi tiết và trừ kho.
        var huge = await env.AddProductAsync(stock: 5, price: 9_000_000_000_000m);
        var customer = await env.AddCustomerAsync();
        await env.AddToCartAsync(customer, huge, 2);

        var result = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([huge]));

        Assert.NotNull(result.Error);
        Assert.IsNotType<InvalidOperationException>(result.Error);
        await AssertNothingChangedAsync(env, customer, huge, 5, cartLines: 1);
    }

    private static async Task AssertNothingChangedAsync(SqlServerRaceDb env, int customer, int product, int stock, int cartLines)
    {
        Assert.Equal(stock, await env.StockAsync(product));
        await using var ctx = env.NewContext();
        Assert.Empty(await ctx.DonHangs.Where(x => x.maKH == customer).ToListAsync());
        Assert.Empty(await ctx.ChiTietDonHangs.ToListAsync());
        Assert.Equal(cartLines, await ctx.ChiTietGioHangs.CountAsync(x => x.GioHang!.maKH == customer));
    }
}
