using DoAnLTW.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Migrations;

[DbContext(typeof(DbContext_TuiXach))]
[Migration("20261130120000_SplitBackOfficeRoles")]
public class SplitBackOfficeRoles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE TaiKhoans SET vaiTro = N'Quản trị viên' WHERE vaiTro = N'Người bán' AND tenDangNhap = N'admin'");
        migrationBuilder.Sql("UPDATE TaiKhoans SET vaiTro = N'Nhân viên bán hàng' WHERE vaiTro = N'Người bán'");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE TaiKhoans SET vaiTro = N'Người bán' WHERE vaiTro IN (N'Quản trị viên', N'Nhân viên bán hàng')");
    }
}
