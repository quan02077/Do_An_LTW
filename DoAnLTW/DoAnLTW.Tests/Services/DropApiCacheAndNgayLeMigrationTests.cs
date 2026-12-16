using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Tests.Services;

public class DropApiCacheAndNgayLeMigrationTests
{
    [SqlServerFact]
    public async Task UpDropsPopulatedCaches_DownRecreatesEmptyTablesAndIndexes()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var name = "BaSau_DropApiCache_" + Guid.NewGuid().ToString("N");
        var cs = new SqlConnectionStringBuilder(master) { InitialCatalog = name, TrustServerCertificate = true };
        try
        {
            await using (var admin = new SqlConnection(master))
            {
                await admin.OpenAsync();
                await using var create = admin.CreateCommand();
                create.CommandText = $"CREATE DATABASE [{name}]";
                await create.ExecuteNonQueryAsync();
            }
            var options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseSqlServer(cs.ConnectionString).Options;
            await using var db = new DbContext_TuiXach(options);
            var migrator = db.Database.GetService<IMigrator>();
            await migrator.MigrateAsync("20261216041041_DropCustomDesign");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO ApiCache (Khoa,Nguon,ContentType,DuLieu,TaoLuc,LanTruyCapCuoi,KichThuoc) VALUES ('sample','llm','text/plain',0x01,GETUTCDATE(),GETUTCDATE(),1)");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO NgayLeCache (Ngay,Ten,Nam,NguonDuLieu,CapNhatLuc) VALUES ('2026-09-02',N'Quốc khánh',2026,'Tallyfy',GETUTCDATE())");
            await migrator.MigrateAsync();
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name IN ('ApiCache','NgayLeCache')").SingleAsync());
            await migrator.MigrateAsync("20261216041041_DropCustomDesign");
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name IN ('ApiCache','NgayLeCache')").SingleAsync());
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM ApiCache").SingleAsync());
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM NgayLeCache").SingleAsync());
            Assert.Equal(5, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.indexes WHERE object_id IN (OBJECT_ID('ApiCache'),OBJECT_ID('NgayLeCache')) AND name LIKE 'IX_%'").SingleAsync());
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var admin = new SqlConnection(master);
            await admin.OpenAsync();
            await using var drop = admin.CreateCommand();
            drop.CommandText = $"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END";
            await drop.ExecuteNonQueryAsync();
        }
    }
}
