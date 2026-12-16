using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Tests.Services;

public class DropTradeInMigrationTests
{
    [SqlServerFact]
    public async Task UpDropsPopulatedTables_DownRecreatesSchemaWithoutRows()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var name = "BaSau_DropTradeIn_" + Guid.NewGuid().ToString("N");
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
            await migrator.MigrateAsync("20261215152829_MoveStoreSettingsToConfiguration");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO BangGiaThuCus (CapNhatLuc,GiaThu,Hang,TinhTrang) VALUES (GETUTCDATE(),100,'Test','A')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO TaiKhoans (tenDangNhap,matKhau,vaiTro) VALUES ('migration_customer','x','KhachHang')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO KhachHangs (maTK,hoTen) VALUES ((SELECT TOP 1 maTK FROM TaiKhoans ORDER BY maTK DESC),'Test')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO YeuCauThuCus (MaKH,CapNhatLuc,GiaUocTinh,Hang,LoaiTui,MaTra,TaoLuc,ThuongHieu,TinhTrang,TrangThai) VALUES ((SELECT TOP 1 maKH FROM KhachHangs ORDER BY maKH DESC),GETUTCDATE(),100,'Test','Bag','MIGRATIONTEST001',GETUTCDATE(),'Brand','A','Moi')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO AnhThuCus (YeuCauThuCuId,LoaiTep,TenLuu) VALUES ((SELECT TOP 1 Id FROM YeuCauThuCus ORDER BY Id DESC),'image/png','sample.png')");
            await migrator.MigrateAsync();
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name IN ('AnhThuCus','BangGiaThuCus','YeuCauThuCus')").SingleAsync());
            await migrator.MigrateAsync("20261215152829_MoveStoreSettingsToConfiguration");
            Assert.Equal(3, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name IN ('AnhThuCus','BangGiaThuCus','YeuCauThuCus')").SingleAsync());
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM YeuCauThuCus").SingleAsync());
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
