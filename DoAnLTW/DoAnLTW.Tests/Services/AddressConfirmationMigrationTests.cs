using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Tests.Services;

public class AddressConfirmationMigrationTests
{
    [SqlServerFact]
    public async Task MigrationBackfillsExistingOrders_AndWorksOnEmptyDatabase()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        foreach (var populated in new[] { false, true })
        {
            var name = "BaSau_AddrConfirm_" + Guid.NewGuid().ToString("N");
            var cs = new SqlConnectionStringBuilder(master) { InitialCatalog = name, TrustServerCertificate = true };
            try
            {
                await using (var admin = new SqlConnection(master))
                {
                    await admin.OpenAsync();
                    await using var command = admin.CreateCommand();
                    command.CommandText = $"CREATE DATABASE [{name}]";
                    await command.ExecuteNonQueryAsync();
                }
                var options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseSqlServer(cs.ConnectionString).Options;
                await using var db = new DbContext_TuiXach(options);
                var migrator = db.Database.GetService<IMigrator>();
                await migrator.MigrateAsync("20261216052027_DropAddressBook");
                if (populated)
                {
                    await db.Database.ExecuteSqlRawAsync("INSERT INTO TaiKhoans (tenDangNhap,matKhau,vaiTro) VALUES ('receiver_migration','x','KhachHang')");
                    await db.Database.ExecuteSqlRawAsync("INSERT INTO KhachHangs (maTK,hoTen) VALUES ((SELECT TOP 1 maTK FROM TaiKhoans ORDER BY maTK DESC),'Test')");
                    await db.Database.ExecuteSqlRawAsync("INSERT INTO DonHangs (maKH,ngayDat,tongTien,trangThai,diaChiNhan,tenNguoiNhan,sdtNguoiNhan,phuongThucThanhToan,trangThaiThanhToan,phiGoiQua,phiVanChuyen) SELECT TOP 1 maKH,'2026-01-02T03:04:05',1000,N'Chờ duyệt',N'Địa chỉ',N'Tên','0900000001','COD','ChuaThanhToan',0,0 FROM KhachHangs ORDER BY maKH DESC");
                }
                await migrator.MigrateAsync();
                var count = await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM DonHangs WHERE XacNhanDiaChiLuc IS NULL").SingleAsync();
                Assert.Equal(0, count);
                if (populated)
                    Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM DonHangs WHERE XacNhanDiaChiLuc = ngayDat").SingleAsync());
            }
            finally
            {
                SqlConnection.ClearAllPools();
                await using var admin = new SqlConnection(master);
                await admin.OpenAsync();
                await using var command = admin.CreateCommand();
                command.CommandText = $"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END";
                await command.ExecuteNonQueryAsync();
            }
        }
    }
}
