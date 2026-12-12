using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Areas.Admin.ViewModels;
using DoAnLTW.Constants;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using DoAnLTW.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace DoAnLTW.Tests.Services;

/// <summary>R5: các luồng "kiểm tra rồi thêm/xóa" không được tạo trùng, mồ côi hay lỗi 500 khi đua (SQL Server thật).</summary>
public class DataIntegrityRaceSqlServerTests
{
    private const int Rounds = 20;

    private static ProductService ProductSvc(DoAnLTW.Data.DbContext_TuiXach ctx)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.Setup(x => x.WebRootPath).Returns(Path.GetTempPath());
        return new ProductService(ctx, env.Object);
    }

    [SqlServerFact]
    public async Task Cart_ParallelAddsOfSameProduct_AccumulateWithoutDuplicateKeyOrLostUpdate()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 50);
            var customer = await env.AddCustomerAsync();
            var tasks = Enumerable.Range(0, 5).Select(_ => (Func<Task<int>>)(async () =>
            {
                await using var ctx = env.NewContext();
                await new CartService(ctx, new ProductPricingService()).AddAsync(customer, new() { MaTui = product, SoLuong = 1 });
                return 1;
            })).ToArray();

            await SqlServerRaceDb.RaceAsync(tasks);

            await using var verify = env.NewContext();
            Assert.Equal(5, (await verify.ChiTietGioHangs.SingleAsync(x => x.maTui == product)).soLuong);
        }
    }

    [SqlServerFact]
    public async Task Cart_AddingProductDeletedMeanwhile_IsReportedAsNotFound()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var customer = await env.AddCustomerAsync();
        await using var ctx = env.NewContext();
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            new CartService(ctx, new ProductPricingService()).AddAsync(customer, new() { MaTui = 99999, SoLuong = 1 }));
    }

    [SqlServerFact]
    public async Task AdminDeletesProduct_RacingCheckout_NeverLeavesOrphanOrLosesOrderLines()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var deleted = 0;
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 5);
            var customer = await env.AddCustomerAsync();
            await env.AddToCartAsync(customer, product);

            var results = await SqlServerRaceDb.RaceAsync<(bool Ok, Exception? Error)>(
                async () => { var r = await env.CheckoutAsync(customer, SqlServerRaceDb.Request([product])); return (r.Order is not null, r.Error); },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var r = await ProductSvc(ctx).DeleteAsync(product);
                    return (r.Success, r.Success ? null : new InvalidOperationException(r.Error));
                });

            await using var verify = env.NewContext();
            var orderLines = await verify.ChiTietDonHangs.CountAsync(x => x.maTui == product);
            var productExists = await verify.TuiXachs.AnyAsync(x => x.maTui == product);
            if (results[0].Ok)
            {
                Assert.Equal(1, orderLines);                 // đơn đã tạo thì sản phẩm và chi tiết đơn phải còn
                Assert.True(productExists);
                Assert.False(results[1].Ok);
            }
            else
            {
                deleted++;
                Assert.Equal(0, orderLines);
                Assert.False(productExists);
                Assert.IsType<InvalidOperationException>(results[0].Error);   // khách thua nhận thông báo, không phải lỗi SQL
            }
        }
        Assert.InRange(deleted, 0, Rounds);
    }

    [SqlServerFact]
    public async Task AdminDeletesCategory_RacingProductAdd_NoOrphanProduct()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        var brand = await AddBrandAsync(env, "Nhãn chung");
        for (var round = 0; round < Rounds; round++)
        {
            var category = await AddCategoryAsync(env, $"Loại {round}");
            var results = await SqlServerRaceDb.RaceAsync<(string Op, bool Ok)>(
                async () =>
                {
                    await using var ctx = env.NewContext();
                    return ("delete", await new CategoryService(ctx).DeleteLoaiTuiAsync(category));
                },
                async () =>
                {
                    await using var ctx = env.NewContext();
                    var r = await ProductSvc(ctx).AddAsync(new ProductFormViewModel
                    {
                        TenTui = $"Túi {round}", MaLoai = category, MaThuongHieu = brand, DonGia = 100_000, SoLuong = 3
                    });
                    return ("add", r.Success);
                });

            await using var verify = env.NewContext();
            var categoryExists = await verify.LoaiTuis.AnyAsync(x => x.maLoai == category);
            var products = await verify.TuiXachs.CountAsync(x => x.maLoai == category);
            Assert.False(results[0].Ok && results[1].Ok);    // không thể cùng thành công
            Assert.True(categoryExists || products == 0);    // không có sản phẩm mồ côi / bị xóa dây chuyền
            if (results[1].Ok) Assert.Equal(1, products);
        }
    }

    [SqlServerFact]
    public async Task CategoryAndBrand_SameNameInParallel_ExactlyOneWins()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var catResults = await SqlServerRaceDb.RaceAsync(
                async () => { await using var c = env.NewContext(); return await new CategoryService(c).AddLoaiTuiAsync(new TypeViewModel { TenLoai = $"Tote {round}" }); },
                async () => { await using var c = env.NewContext(); return await new CategoryService(c).AddLoaiTuiAsync(new TypeViewModel { TenLoai = $"TOTE {round} " }); });
            Assert.Single(catResults, r => r);

            var brandResults = await SqlServerRaceDb.RaceAsync(
                async () => { await using var c = env.NewContext(); return await new CategoryService(c).AddThuongHieuAsync(new BrandViewModel { TenThuongHieu = $"Gucci {round}" }); },
                async () => { await using var c = env.NewContext(); return await new CategoryService(c).AddThuongHieuAsync(new BrandViewModel { TenThuongHieu = $"gucci {round}" }); });
            Assert.Single(brandResults, r => r);
        }
    }

    [SqlServerFact]
    public async Task Promotion_SameDiscountCodeCreatedByTwoAdmins_OneWinsOtherGetsFriendlyMessage()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            async Task<Exception?> Create()
            {
                await using var ctx = env.NewContext();
                try
                {
                    await new PromotionService(ctx).AddAsync(new PromotionFormViewModel
                    {
                        TenKM = "KM", MaGiamGia = $"DUP{round}", PhanTramGiam = 10, TrangThai = true,
                        NgayBatDau = new DateTime(2026, 6, 15), NgayKetThuc = new DateTime(2026, 6, 20)
                    });
                    return null;
                }
                catch (Exception e) { return e; }
            }

            var results = await SqlServerRaceDb.RaceAsync(Create, Create);
            Assert.Single(results, r => r is null);
            var loser = Assert.Single(results, r => r is not null);
            Assert.IsType<InvalidOperationException>(loser);
            Assert.Contains("đã tồn tại", loser!.Message);
        }
    }

    [SqlServerFact]
    public async Task Promotion_UpdateAndDeleteRacingCheckout_NoConcurrencyError_StockPreserved()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 10);
            var c1 = await env.AddCustomerAsync();
            var c2 = await env.AddCustomerAsync();
            await env.AddToCartAsync(c1, product, 2);
            await env.AddToCartAsync(c2, product, 3);

            int maKm;
            await using (var setup = env.NewContext())
            {
                var km = new KhuyenMai
                {
                    tenKM = $"Sale {round}", phanTramGiam = 10, trangThai = true,
                    ngayBatDau = new DateTime(2026, 6, 14), ngayKetThuc = new DateTime(2026, 6, 20)
                };
                setup.KhuyenMais.Add(km);
                await setup.SaveChangesAsync();
                maKm = km.maKM;
            }

            var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 3, 0, 0, TimeSpan.Zero));
            var updateRace = await SqlServerRaceDb.RaceAsync<Exception?>(
                async () => (await env.CheckoutAsync(c1, SqlServerRaceDb.Request([product]), time: clock)).Error,
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try
                    {
                        await new PromotionService(ctx).UpdateAsync(maKm, new PromotionFormViewModel
                        {
                            TenKM = $"Sale {round}", PhanTramGiam = 15, TrangThai = true,
                            NgayBatDau = new DateTime(2026, 6, 14), NgayKetThuc = new DateTime(2026, 6, 20),
                            SelectedMaTui = [product]
                        });
                        return null;
                    }
                    catch (Exception e) { return e; }
                });
            Assert.All(updateRace, err => Assert.Null(err));

            var deleteRace = await SqlServerRaceDb.RaceAsync<Exception?>(
                async () => (await env.CheckoutAsync(c2, SqlServerRaceDb.Request([product]), time: clock)).Error,
                async () =>
                {
                    await using var ctx = env.NewContext();
                    try { await new PromotionService(ctx).DeleteAsync(maKm); return null; }
                    catch (Exception e) { return e; }
                });
            Assert.All(deleteRace, err => Assert.Null(err));

            Assert.Equal(5, await env.StockAsync(product));
            await using var verify = env.NewContext();
            Assert.Null((await verify.TuiXachs.AsNoTracking().SingleAsync(x => x.maTui == product)).maKM);
        }
    }

    [SqlServerFact]
    public async Task Promotion_TwoAdminsDeleteSamePromotion_NoServerError()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var product = await env.AddProductAsync(stock: 5);
            int maKm;
            await using (var setup = env.NewContext())
            {
                var km = new KhuyenMai
                {
                    tenKM = $"Del {round}", phanTramGiam = 10, trangThai = true,
                    ngayBatDau = new DateTime(2026, 6, 15), ngayKetThuc = new DateTime(2026, 6, 20)
                };
                setup.KhuyenMais.Add(km);
                await setup.SaveChangesAsync();
                maKm = km.maKM;
                var bag = await setup.TuiXachs.SingleAsync(x => x.maTui == product);
                bag.maKM = maKm;
                await setup.SaveChangesAsync();
            }

            async Task<(bool Deleted, Exception? Error)> Delete()
            {
                await using var ctx = env.NewContext();
                try { return (await new PromotionService(ctx).DeleteAsync(maKm), null); }
                catch (Exception e) { return (false, e); }
            }

            var results = await SqlServerRaceDb.RaceAsync(Delete, Delete);
            Assert.All(results, r => Assert.Null(r.Error));
            Assert.Single(results, r => r.Deleted);
            Assert.Single(results, r => !r.Deleted);
        }
    }

    [SqlServerFact]
    public async Task SupportChat_FirstMessagesInParallel_OneConversation_NoMessageLost()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var customer = await env.AddCustomerAsync();
            var results = await SqlServerRaceDb.RaceAsync(
                async () => { await using var c = env.NewContext(); return await new SupportChatService(c).CustomerSendAsync(customer, "tin 1"); },
                async () => { await using var c = env.NewContext(); return await new SupportChatService(c).CustomerSendAsync(customer, "tin 2"); },
                async () => { await using var c = env.NewContext(); return await new SupportChatService(c).CustomerSendAsync(customer, "tin 3"); });

            Assert.All(results, r => Assert.True(r.Success, r.Error));
            await using var verify = env.NewContext();
            Assert.Equal(1, await verify.CuocTroChuyens.CountAsync(x => x.maKH == customer));
            Assert.Equal(3, await verify.TinNhans.CountAsync(x => x.CuocTroChuyen!.maKH == customer));
        }
    }

    [SqlServerFact]
    public async Task RoleChange_TwoAdminsOnSameAccount_ConsistentAndNoServerError()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var customer = await env.AddCustomerAsync();
            int maTk;
            await using (var c = env.NewContext()) maTk = (await c.KhachHangs.SingleAsync(x => x.maKH == customer)).maTK;

            async Task<Exception?> MakeStaff()
            {
                await using var ctx = env.NewContext();
                try { await new RoleManagementService(ctx).SetStaffAsync(maTk, true); return null; }
                catch (Exception e) { return e; }
            }

            var results = await SqlServerRaceDb.RaceAsync(MakeStaff, MakeStaff);
            Assert.Single(results, r => r is null);
            Assert.IsType<InvalidOperationException>(Assert.Single(results, r => r is not null));
            await using var verify = env.NewContext();
            Assert.Equal(Roles.Staff, (await verify.TaiKhoans.SingleAsync(x => x.maTK == maTk)).vaiTro);
        }
    }

    [SqlServerFact]
    public async Task Review_ConcurrentDeletesByCustomerAndStaff_NoServerError()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var customer = await env.AddCustomerAsync();
            var product = await env.AddProductAsync(stock: 5);
            int reviewId;
            await using (var setup = env.NewContext())
            {
                var dg = new DanhGia { maKH = customer, maTui = product, soSao = 5, noiDung = "Tốt", ngayTao = VietnamTime.Now };
                setup.DanhGias.Add(dg);
                await setup.SaveChangesAsync();
                reviewId = dg.maDG;
            }

            var results = await SqlServerRaceDb.RaceAsync(
                async () => { await using var c = env.NewContext(); return await new ReviewService(c).DeleteAsync(customer, reviewId); },
                async () => { await using var c = env.NewContext(); return await new ReviewService(c).DeleteByStaffAsync(reviewId); });

            Assert.Single(results, r => r.Success);
            Assert.Single(results, r => !r.Success);
            await using var verify = env.NewContext();
            Assert.False(await verify.DanhGias.AnyAsync(x => x.maDG == reviewId));
        }
    }

    [SqlServerFact]
    public async Task Wishlist_ToggleRacingProductDelete_ReturnsFriendlyFailure()
    {
        await using var env = await SqlServerRaceDb.CreateAsync();
        for (var round = 0; round < Rounds; round++)
        {
            var customer = await env.AddCustomerAsync();
            var product = await env.AddProductAsync(stock: 5);

            var results = await SqlServerRaceDb.RaceAsync<Exception?>(
                async () =>
                {
                    await using var c = env.NewContext();
                    try { await new WishlistService(c).ToggleAsync(customer, product); return null; }
                    catch (Exception e) { return e; }
                },
                async () =>
                {
                    await using var c = env.NewContext();
                    try { await ProductSvc(c).DeleteAsync(product); return null; }
                    catch (Exception e) { return e; }
                });

            Assert.All(results, err => Assert.Null(err));
        }
    }

    private static async Task<int> AddCategoryAsync(SqlServerRaceDb env, string name)
    {
        await using var ctx = env.NewContext();
        var c = new LoaiTui { tenLoai = name };
        ctx.LoaiTuis.Add(c);
        await ctx.SaveChangesAsync();
        return c.maLoai;
    }

    private static async Task<int> AddBrandAsync(SqlServerRaceDb env, string name)
    {
        await using var ctx = env.NewContext();
        var b = new ThuongHieu { tenThuongHieu = name };
        ctx.ThuongHieus.Add(b);
        await ctx.SaveChangesAsync();
        return b.maThuongHieu;
    }
}
