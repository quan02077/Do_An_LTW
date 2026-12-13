using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CauHinhCuaHang",
                columns: table => new
                {
                    Khoa = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    GiaTri = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    KieuDuLieu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CapNhatBoi = table.Column<int>(type: "int", nullable: true)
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
                    Khoa = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    GiaTriCu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GiaTriMoi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NguoiSuaId = table.Column<int>(type: "int", nullable: true),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CauHinhCuaHang");

            migrationBuilder.DropTable(
                name: "NhatKyCauHinh");
        }
    }
}
