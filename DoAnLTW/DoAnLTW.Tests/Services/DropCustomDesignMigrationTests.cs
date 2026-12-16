using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Tests.Services;

public class DropCustomDesignMigrationTests
{
    [SqlServerFact]
    public async Task UpDropsPopulatedTables_DownRecreatesSchemaWithoutRows()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var name = "BaSau_DropCustomDesign_" + Guid.NewGuid().ToString("N");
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
            await migrator.MigrateAsync("20261216034928_DropSerialTui");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO TaiKhoans (tenDangNhap,matKhau,vaiTro) VALUES ('migration_customer','x','KhachHang')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO KhachHangs (maTK,hoTen) VALUES ((SELECT TOP 1 maTK FROM TaiKhoans ORDER BY maTK DESC),'Test')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO YeuCauThietKes (MaKH,CapNhatLuc,ChatLieu,LoaiTui,MauSac,NganSach,TaoLuc,TrangThai) VALUES ((SELECT TOP 1 maKH FROM KhachHangs ORDER BY maKH DESC),GETUTCDATE(),'Canvas','Tote','Red',100,GETUTCDATE(),'Moi')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO AnhThamKhaoThietKes (YeuCauThietKeId,LoaiTep,TenLuu) VALUES ((SELECT TOP 1 Id FROM YeuCauThietKes ORDER BY Id DESC),'image/png','sample.png')");
            await migrator.MigrateAsync();
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name IN ('AnhThamKhaoThietKes','YeuCauThietKes')").SingleAsync());
            await migrator.MigrateAsync("20261216034928_DropSerialTui");
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name IN ('AnhThamKhaoThietKes','YeuCauThietKes')").SingleAsync());
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM YeuCauThietKes").SingleAsync());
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
