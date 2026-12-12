using DoAnLTW.Areas.Admin.Services;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using DoAnLTW.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DoAnLTW.Tests.TestHelpers;

/// <summary>
/// Tạo một CSDL SQL Server thật tạm thời (BaSau_StockTest_&lt;guid&gt;) cho các test đua nhau; xóa khi dispose.
/// Chỉ chạy khi có biến môi trường BASAU_TEST_SQLSERVER_MASTER.
/// </summary>
public sealed class SqlServerRaceDb : IAsyncDisposable
{
    private readonly string _master;
    private readonly string _database;
    private int _seq;
    public DbContextOptions<DbContext_TuiXach> Options { get; }
    public Mock<INotificationService> Notifications { get; } = new();

    private SqlServerRaceDb(string master)
    {
        _master = master;
        _database = "BaSau_StockTest_" + Guid.NewGuid().ToString("N");
        var builder = new SqlConnectionStringBuilder(master) { InitialCatalog = _database, TrustServerCertificate = true };
        Options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseSqlServer(builder.ConnectionString).Options;
    }

    public static async Task<SqlServerRaceDb> CreateAsync()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var db = new SqlServerRaceDb(master);
        await using var ctx = db.NewContext();
        await ctx.Database.EnsureCreatedAsync();
        return db;
    }

    public DbContext_TuiXach NewContext() => new(Options);

    public OrderService Orders(DbContext_TuiXach ctx, TimeProvider? time = null) =>
        new(ctx, new ProductPricingService(), Notifications.Object, Mock.Of<IOrderEmailQueue>(),
            NullLogger<OrderService>.Instance, time);

    public AdminOrderService AdminOrders(DbContext_TuiXach ctx, TimeProvider? time = null) =>
        new(ctx, Notifications.Object, time);

    public async Task<int> AddCustomerAsync(DateTime? birthday = null, bool vip = false)
    {
        var n = Interlocked.Increment(ref _seq);
        await using var ctx = NewContext();
        var account = new TaiKhoan { tenDangNhap = $"race{n}", matKhau = "test", vaiTro = Roles.Customer };
        var customer = new KhachHang { TaiKhoan = account, hoTen = $"Khách {n}", email = $"race{n}@example.com", ngaySinh = birthday, isVip = vip };
        ctx.TaiKhoans.Add(account);
        ctx.KhachHangs.Add(customer);
        await ctx.SaveChangesAsync();
        return customer.maKH;
    }

    public async Task<int> AddProductAsync(int stock, decimal price = 500_000m)
    {
        var n = Interlocked.Increment(ref _seq);
        await using var ctx = NewContext();
        var category = await ctx.LoaiTuis.FirstOrDefaultAsync() ?? new LoaiTui { tenLoai = "Túi" };
        var brand = await ctx.ThuongHieus.FirstOrDefaultAsync() ?? new ThuongHieu { tenThuongHieu = "Nhãn" };
        var product = new TuiXach { tenTui = $"Túi {n}", LoaiTui = category, ThuongHieu = brand, donGia = price, soLuong = stock };
        ctx.TuiXachs.Add(product);
        await ctx.SaveChangesAsync();
        return product.maTui;
    }

    public async Task AddToCartAsync(int maKh, int maTui, int qty = 1)
    {
        await using var ctx = NewContext();
        await new CartService(ctx, new ProductPricingService()).AddAsync(maKh, new() { MaTui = maTui, SoLuong = qty });
    }

    public static CheckoutViewModel Request(IEnumerable<int> products, string method = PaymentMethod.COD, string? code = null) => new()
    {
        SelectedMaTui = products.ToList(), TenNguoiNhan = "Khách", SdtNguoiNhan = "0901234567",
        DiaChiNhan = "HCM", PhuongThucThanhToan = method, MaGiamGia = code
    };

    /// <summary>Đặt hàng bằng một DbContext riêng (như một request độc lập); trả về lỗi nếu có.</summary>
    public async Task<(OrderViewModel? Order, Exception? Error)> CheckoutAsync(int maKh, CheckoutViewModel request, TimeProvider? time = null)
    {
        await using var ctx = NewContext();
        try { return (await Orders(ctx, time).CheckoutAsync(maKh, request), null); }
        catch (Exception e) { return (null, e); }
    }

    public async Task<int> StockAsync(int maTui)
    {
        await using var ctx = NewContext();
        return (await ctx.TuiXachs.AsNoTracking().SingleAsync(x => x.maTui == maTui)).soLuong;
    }

    public async Task<DonHang> OrderAsync(int maDh)
    {
        await using var ctx = NewContext();
        return await ctx.DonHangs.AsNoTracking().SingleAsync(x => x.maDH == maDh);
    }

    /// <summary>Chạy các tác vụ cùng lúc sau một hàng rào để tăng khả năng chúng thật sự chồng lên nhau.</summary>
    public static async Task<T[]> RaceAsync<T>(params Func<Task<T>>[] actions)
    {
        var gate = new TaskCompletionSource();
        var tasks = actions.Select(a => Task.Run(async () => { await gate.Task; return await a(); })).ToArray();
        await Task.Delay(50);
        gate.SetResult();
        return await Task.WhenAll(tasks);
    }

    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearAllPools();
        await using var connection = new SqlConnection(new SqlConnectionStringBuilder(_master) { InitialCatalog = "master", TrustServerCertificate = true }.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"IF DB_ID(N'{_database}') IS NOT NULL BEGIN ALTER DATABASE [{_database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_database}]; END";
        await command.ExecuteNonQueryAsync();
    }
}
