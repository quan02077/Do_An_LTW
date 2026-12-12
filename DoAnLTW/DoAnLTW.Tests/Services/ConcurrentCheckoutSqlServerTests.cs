using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.Services;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")))
            Skip = "Cần BASAU_TEST_SQLSERVER_MASTER để kiểm tra giao dịch SQL Server thật.";
    }
}

public class ConcurrentCheckoutSqlServerTests
{
    [SqlServerFact]
    public async Task TwoConcurrentCheckouts_CannotOversellOnRealSqlServer()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;

        var database = "BaSau_StockTest_" + Guid.NewGuid().ToString("N");
        var builder = new SqlConnectionStringBuilder(master) { InitialCatalog = database, TrustServerCertificate = true };
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseSqlServer(builder.ConnectionString).Options;
        int firstCustomer;
        int secondCustomer;
        try
        {
            await using (var setup = new DbContext_TuiXach(options))
            {
                await setup.Database.EnsureCreatedAsync();
                var firstAccount = new TaiKhoan { tenDangNhap = "stock1", matKhau = "test", vaiTro = Roles.Customer };
                var secondAccount = new TaiKhoan { tenDangNhap = "stock2", matKhau = "test", vaiTro = Roles.Customer };
                setup.TaiKhoans.AddRange(firstAccount, secondAccount);
                var first = new KhachHang { TaiKhoan = firstAccount, hoTen = "Khách 1" };
                var second = new KhachHang { TaiKhoan = secondAccount, hoTen = "Khách 2" };
                setup.KhachHangs.AddRange(first, second);
                var category = new LoaiTui { tenLoai = "Túi" };
                var brand = new ThuongHieu { tenThuongHieu = "Nhãn" };
                setup.LoaiTuis.Add(category);
                setup.ThuongHieus.Add(brand);
                setup.TuiXachs.Add(new TuiXach { tenTui = "Túi", LoaiTui = category, ThuongHieu = brand, donGia = 100, soLuong = 5 });
                await setup.SaveChangesAsync();
                firstCustomer = first.maKH;
                secondCustomer = second.maKH;
                var cart = new CartService(setup, new ProductPricingService());
                await cart.AddAsync(firstCustomer, new() { MaTui = 1, SoLuong = 4 });
                await cart.AddAsync(secondCustomer, new() { MaTui = 1, SoLuong = 4 });
            }

            async Task<bool> Checkout(int customer)
            {
                await using var db = new DbContext_TuiXach(options);
                var pricing = new ProductPricingService();
                var service = new OrderService(db, pricing, Mock.Of<INotificationService>(), Mock.Of<IOrderEmailQueue>(), NullLogger<OrderService>.Instance);
                var request = new CheckoutViewModel
                {
                    SelectedMaTui = [1], TenNguoiNhan = "Khách", SdtNguoiNhan = "0901234567",
                    DiaChiNhan = "HCM", PhuongThucThanhToan = PaymentMethod.COD
                };
                try { await service.CheckoutAsync(customer, request); return true; }
                catch (Exception e) when (e is InvalidOperationException or DbUpdateException or SqlException) { return false; }
            }

            var attempts = await Task.WhenAll(Task.Run(() => Checkout(firstCustomer)), Task.Run(() => Checkout(secondCustomer)));
            await using var verify = new DbContext_TuiXach(options);
            Assert.Single(attempts.Where(x => x));
            Assert.Equal(1, (await verify.TuiXachs.SingleAsync()).soLuong);
            Assert.Single(await verify.DonHangs.ToListAsync());
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var connection = new SqlConnection(new SqlConnectionStringBuilder(master) { InitialCatalog = "master", TrustServerCertificate = true }.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"IF DB_ID(N'{database}') IS NOT NULL BEGIN ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]; END";
            await command.ExecuteNonQueryAsync();
        }
    }
}
