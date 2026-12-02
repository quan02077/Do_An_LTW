using DoAnLTW.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DoAnLTW.Migrations;

[DbContext(typeof(DbContext_TuiXach))]
[Migration("20261130150000_AddBirthdayDiscount")]
public class AddBirthdayDiscount : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(name: "ngaySinh", table: "KhachHangs", type: "date", nullable: true);
        migrationBuilder.AddColumn<string>(name: "maGiamGia", table: "KhuyenMais", type: "nvarchar(30)", maxLength: 30, nullable: true);
        migrationBuilder.AddColumn<string>(name: "maGiamGia", table: "DonHangs", type: "nvarchar(30)", maxLength: 30, nullable: true);
        migrationBuilder.AddColumn<decimal>(name: "soTienGiamGia", table: "DonHangs", type: "decimal(15,2)", nullable: false, defaultValue: 0m);
        migrationBuilder.CreateIndex(name: "IX_DonHangs_maKH_maGiamGia_ngayDat", table: "DonHangs",
            columns: new[] { "maKH", "maGiamGia", "ngayDat" });
        migrationBuilder.CreateIndex(name: "IX_KhuyenMais_maGiamGia", table: "KhuyenMais",
            column: "maGiamGia", unique: true, filter: "[maGiamGia] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_DonHangs_maKH_maGiamGia_ngayDat", table: "DonHangs");
        migrationBuilder.DropIndex(name: "IX_KhuyenMais_maGiamGia", table: "KhuyenMais");
        migrationBuilder.DropColumn(name: "ngaySinh", table: "KhachHangs");
        migrationBuilder.DropColumn(name: "maGiamGia", table: "DonHangs");
        migrationBuilder.DropColumn(name: "maGiamGia", table: "KhuyenMais");
        migrationBuilder.DropColumn(name: "soTienGiamGia", table: "DonHangs");
    }
}
