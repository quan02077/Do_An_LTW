using DoAnLTW.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Tests.Services;

public class MergeBagSpecsMigrationTests
{
    [SqlServerFact]
    public async Task UpAndDownPreserveSpecsAndProductsWithoutSpecs()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var name = "BaSau_MergeSpecs_" + Guid.NewGuid().ToString("N");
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
            await migrator.MigrateAsync("20261216044011_DropApiCacheAndNgayLe");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO ThuongHieus (tenThuongHieu) VALUES ('Migration brand')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO LoaiTuis (tenLoai) VALUES ('Migration type')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO TuiXachs (tenTui,maThuongHieu,maLoai,donGia,soLuong,NgayTao) SELECT v.Ten, b.maThuongHieu, l.maLoai, 100, 1, GETUTCDATE() FROM (VALUES ('With specs'),('Without specs')) AS v(Ten) CROSS JOIN ThuongHieus b CROSS JOIN LoaiTuis l");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO ThongSoTuis (MaTui,ChatLieu,MauSac,RongCm,CaoCm,SauCm,TrongLuongGram) SELECT maTui,'Canvas','Blue',30.5,20.0,9.5,450 FROM TuiXachs WHERE tenTui='With specs'");
            await migrator.MigrateAsync();
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM TuiXachs WHERE tenTui='With specs' AND ChatLieu='Canvas' AND MauSac='Blue' AND RongCm=30.5 AND CaoCm=20 AND SauCm=9.5 AND TrongLuongGram=450").SingleAsync());
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM TuiXachs WHERE tenTui='Without specs' AND ChatLieu IS NULL AND MauSac IS NULL AND RongCm IS NULL AND CaoCm IS NULL AND SauCm IS NULL AND TrongLuongGram IS NULL").SingleAsync());
            await migrator.MigrateAsync("20261216044011_DropApiCacheAndNgayLe");
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM ThongSoTuis s JOIN TuiXachs p ON p.maTui=s.MaTui WHERE p.tenTui='With specs' AND s.ChatLieu='Canvas' AND s.MauSac='Blue' AND s.RongCm=30.5 AND s.CaoCm=20 AND s.SauCm=9.5 AND s.TrongLuongGram=450").SingleAsync());
            Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM ThongSoTuis s JOIN TuiXachs p ON p.maTui=s.MaTui WHERE p.tenTui='Without specs'").SingleAsync());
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
