using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class MoveStoreSettingsToConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CauHinhCuaHang");

            migrationBuilder.DropTable(
                name: "NhatKyCauHinh");

            migrationBuilder.DropTable(
                name: "PhiVanChuyenKhuVuc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CauHinhCuaHang",
                columns: table => new
                {
                    Khoa = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CapNhatBoi = table.Column<int>(type: "int", nullable: true),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GiaTri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    KieuDuLieu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHinhCuaHang", x => x.Khoa);
                    table.CheckConstraint("CK_CauHinhCuaHang_KieuDuLieu", "[KieuDuLieu] IN (N'string', N'decimal', N'int', N'bool')");
                    table.ForeignKey(
                        name: "FK_CauHinhCuaHang_TaiKhoans_CapNhatBoi",
                        column: x => x.CapNhatBoi,
                        principalTable: "TaiKhoans",
                        principalColumn: "maTK",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "NhatKyCauHinh",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NguoiSuaId = table.Column<int>(type: "int", nullable: true),
                    GiaTriCu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GiaTriMoi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Khoa = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    NguoiSuaTen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SuaLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKyCauHinh", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NhatKyCauHinh_TaiKhoans_NguoiSuaId",
                        column: x => x.NguoiSuaId,
                        principalTable: "TaiKhoans",
                        principalColumn: "maTK",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PhiVanChuyenKhuVuc",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HoatDong = table.Column<bool>(type: "bit", nullable: false),
                    MaKhuVuc = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NguongMienPhi = table.Column<decimal>(type: "decimal(15,2)", nullable: true),
                    PhiShip = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    QuanHuyen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TenKhuVuc = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ThoiGianGiaoDuKien = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    TinhThanh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhiVanChuyenKhuVuc", x => x.Id);
                    table.CheckConstraint("CK_PhiVanChuyenKhuVuc_NguongMienPhi", "[NguongMienPhi] IS NULL OR [NguongMienPhi] >= 0");
                    table.CheckConstraint("CK_PhiVanChuyenKhuVuc_PhiShip", "[PhiShip] >= 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CauHinhCuaHang_CapNhatBoi",
                table: "CauHinhCuaHang",
                column: "CapNhatBoi");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyCauHinh_Khoa_SuaLuc",
                table: "NhatKyCauHinh",
                columns: new[] { "Khoa", "SuaLuc" });

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyCauHinh_NguoiSuaId",
                table: "NhatKyCauHinh",
                column: "NguoiSuaId");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyCauHinh_SuaLuc",
                table: "NhatKyCauHinh",
                column: "SuaLuc");

            migrationBuilder.CreateIndex(
                name: "IX_PhiVanChuyenKhuVuc_MaKhuVuc",
                table: "PhiVanChuyenKhuVuc",
                column: "MaKhuVuc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhiVanChuyenKhuVuc_TinhThanh_QuanHuyen",
                table: "PhiVanChuyenKhuVuc",
                columns: new[] { "TinhThanh", "QuanHuyen" });
        }
    }
}
