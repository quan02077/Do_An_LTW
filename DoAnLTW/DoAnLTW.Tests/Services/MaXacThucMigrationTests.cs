using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Tests.Services;

public class MaXacThucMigrationTests
{
    [SqlServerFact]
    public async Task MigrationCopiesBothKindsAndDownRestoresThem()
    {
        var master = Environment.GetEnvironmentVariable("BASAU_TEST_SQLSERVER_MASTER")!;
        var name = "BaSau_MaXacThuc_" + Guid.NewGuid().ToString("N");
        var connection = new SqlConnectionStringBuilder(master) { InitialCatalog = name, TrustServerCertificate = true };
        try
        {
            await using (var admin = new SqlConnection(master))
            {
                await admin.OpenAsync();
                await using var cmd = admin.CreateCommand();
                cmd.CommandText = $"CREATE DATABASE [{name}]";
                await cmd.ExecuteNonQueryAsync();
            }
            var options = new DbContextOptionsBuilder<DbContext_TuiXach>().UseSqlServer(connection.ConnectionString).Options;
            await using var db = new DbContext_TuiXach(options);
            var migrator = db.Database.GetService<IMigrator>();
            await migrator.MigrateAsync("20261213022512_AddEmailVerification");
            var account = new TaiKhoan { tenDangNhap = "migration_test", matKhau = "test", vaiTro = Roles.Customer };
            db.TaiKhoans.Add(account);
            await db.SaveChangesAsync();
            var id = account.maTK;
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO MaXacMinhEmails (MaTK,MaBam,Muoi,HetHan,SoLanThu,DaDung,GuiLuc) VALUES ({id},{new string('A',64)},{new string('B',32)},{new DateTime(2026,12,15,1,0,0)},2,1,{new DateTime(2026,12,15,0,0,0)})");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO PasswordResetTokens (maTK,TokenHash,TaoLuc,HetHan,UsedAt) VALUES ({id},{new string('C',64)},{new DateTime(2026,12,15,0,0,0)},{new DateTime(2026,12,15,1,0,0)},{(DateTime?)null})");
            await migrator.MigrateAsync();
            var rows = await db.MaXacThucs.AsNoTracking().ToListAsync();
            Assert.Equal(2, rows.Count);
            var otp = Assert.Single(rows, x => x.Loai == MaXacThuc.XacMinhEmail);
            Assert.Equal(2, otp.SoLanThu);
            Assert.Equal(otp.TaoLuc, otp.DaDungLuc);
            Assert.Equal(new string('B',32), otp.Muoi);
            var reset = Assert.Single(rows, x => x.Loai == MaXacThuc.DatLaiMatKhau);
            Assert.Equal(new string('C',64), reset.MaBam);
            Assert.Null(reset.Muoi);
            Assert.Null(reset.DaDungLuc);
            await migrator.MigrateAsync("20261213022512_AddEmailVerification");
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM MaXacMinhEmails").SingleAsync());
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM PasswordResetTokens").SingleAsync());
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var admin = new SqlConnection(master);
            await admin.OpenAsync();
            await using var cmd = admin.CreateCommand();
            cmd.CommandText = $"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END";
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
