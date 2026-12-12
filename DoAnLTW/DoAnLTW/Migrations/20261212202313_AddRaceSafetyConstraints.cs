using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddRaceSafetyConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // kiểm tra trước để lỗi rõ ràng, KHÔNG xóa/sửa dữ liệu của người dùng: nếu đã có dòng trùng, migration dừng lại
            // và yêu cầu xử lý thủ công thay vì mất dữ liệu.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM TaiKhoans GROUP BY tenDangNhap HAVING COUNT(*) > 1)
    THROW 50001, N'Có tên đăng nhập trùng trong TaiKhoans; hãy xử lý thủ công rồi chạy lại migration.', 1;
IF EXISTS (SELECT 1 FROM KhachHangs WHERE email IS NOT NULL GROUP BY email HAVING COUNT(*) > 1)
    THROW 50002, N'Có email trùng trong KhachHangs; hãy xử lý thủ công rồi chạy lại migration.', 1;
IF EXISTS (SELECT 1 FROM LoaiTuis GROUP BY tenLoai HAVING COUNT(*) > 1)
    THROW 50003, N'Có tên loại túi trùng; hãy xử lý thủ công rồi chạy lại migration.', 1;
IF EXISTS (SELECT 1 FROM ThuongHieus GROUP BY tenThuongHieu HAVING COUNT(*) > 1)
    THROW 50004, N'Có tên thương hiệu trùng; hãy xử lý thủ công rồi chạy lại migration.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_ChiTietDonHangs_TuiXachs_maTui",
                table: "ChiTietDonHangs");

            migrationBuilder.DropForeignKey(
                name: "FK_TuiXachs_LoaiTuis_maLoai",
                table: "TuiXachs");

            migrationBuilder.DropForeignKey(
                name: "FK_TuiXachs_ThuongHieus_maThuongHieu",
                table: "TuiXachs");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "TuiXachs",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "khoaDatHang",
                table: "DonHangs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThuongHieus_tenThuongHieu",
                table: "ThuongHieus",
                column: "tenThuongHieu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoans_tenDangNhap",
                table: "TaiKhoans",
                column: "tenDangNhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoaiTuis_tenLoai",
                table: "LoaiTuis",
                column: "tenLoai",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KhachHangs_email",
                table: "KhachHangs",
                column: "email",
                unique: true,
                filter: "[email] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DonHangs_khoaDatHang",
                table: "DonHangs",
                column: "khoaDatHang",
                unique: true,
                filter: "[khoaDatHang] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_ChiTietDonHangs_TuiXachs_maTui",
                table: "ChiTietDonHangs",
                column: "maTui",
                principalTable: "TuiXachs",
                principalColumn: "maTui",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TuiXachs_LoaiTuis_maLoai",
                table: "TuiXachs",
                column: "maLoai",
                principalTable: "LoaiTuis",
                principalColumn: "maLoai",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TuiXachs_ThuongHieus_maThuongHieu",
                table: "TuiXachs",
                column: "maThuongHieu",
                principalTable: "ThuongHieus",
                principalColumn: "maThuongHieu",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChiTietDonHangs_TuiXachs_maTui",
                table: "ChiTietDonHangs");

            migrationBuilder.DropForeignKey(
                name: "FK_TuiXachs_LoaiTuis_maLoai",
                table: "TuiXachs");

            migrationBuilder.DropForeignKey(
                name: "FK_TuiXachs_ThuongHieus_maThuongHieu",
                table: "TuiXachs");

            migrationBuilder.DropIndex(
                name: "IX_ThuongHieus_tenThuongHieu",
                table: "ThuongHieus");

            migrationBuilder.DropIndex(
                name: "IX_TaiKhoans_tenDangNhap",
                table: "TaiKhoans");

            migrationBuilder.DropIndex(
                name: "IX_LoaiTuis_tenLoai",
                table: "LoaiTuis");

            migrationBuilder.DropIndex(
                name: "IX_KhachHangs_email",
                table: "KhachHangs");

            migrationBuilder.DropIndex(
                name: "IX_DonHangs_khoaDatHang",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "TuiXachs");

            migrationBuilder.DropColumn(
                name: "khoaDatHang",
                table: "DonHangs");

            migrationBuilder.AddForeignKey(
                name: "FK_ChiTietDonHangs_TuiXachs_maTui",
                table: "ChiTietDonHangs",
                column: "maTui",
                principalTable: "TuiXachs",
                principalColumn: "maTui",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TuiXachs_LoaiTuis_maLoai",
                table: "TuiXachs",
                column: "maLoai",
                principalTable: "LoaiTuis",
                principalColumn: "maLoai",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TuiXachs_ThuongHieus_maThuongHieu",
                table: "TuiXachs",
                column: "maThuongHieu",
                principalTable: "ThuongHieus",
                principalColumn: "maThuongHieu",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
