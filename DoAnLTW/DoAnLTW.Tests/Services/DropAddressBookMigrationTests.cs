using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Tests.Services;

public class DropAddressBookMigrationTests
{
    [SqlServerFact]
    public async Task UpDropsPopulatedAddressBook_DownRecreatesEmptySchemaAndFilteredIndex()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var name = "BaSau_DropAddress_" + Guid.NewGuid().ToString("N");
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
            await migrator.MigrateAsync("20261216051508_MergeBagSpecsIntoProduct");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO TaiKhoans (tenDangNhap,matKhau,vaiTro) VALUES ('migration_customer','x','KhachHang')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO KhachHangs (maTK,hoTen) VALUES ((SELECT TOP 1 maTK FROM TaiKhoans ORDER BY maTK DESC),'Test')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO DiaChiGiaoHangs (MaKH,Nhan,TenNguoiNhan,Sdt,DiaChi,MacDinh,TaoLuc) SELECT maKH,'Home','Test','0123456789','Sample street',1,GETUTCDATE() FROM KhachHangs");
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM DiaChiGiaoHangs").SingleAsync());
            await migrator.MigrateAsync();
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name='DiaChiGiaoHangs'").SingleAsync());
            await migrator.MigrateAsync("20261216051508_MergeBagSpecsIntoProduct");
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM DiaChiGiaoHangs").SingleAsync());
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.indexes WHERE object_id=OBJECT_ID('DiaChiGiaoHangs') AND name='UX_DiaChiGiaoHang_MacDinh' AND is_unique=1 AND has_filter=1").SingleAsync());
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
