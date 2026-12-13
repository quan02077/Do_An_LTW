using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddTradeInRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BangGiaThuCus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Hang = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TinhTrang = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    GiaThu = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BangGiaThuCus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "YeuCauThuCus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaTra = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    MaKH = table.Column<int>(type: "int", nullable: false),
                    LoaiTui = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ThuongHieu = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Hang = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TinhTrang = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    GiaUocTinh = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    GiaChot = table.Column<decimal>(type: "decimal(15,2)", nullable: true),
                    PhanHoi = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaVoucher = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    HanVoucher = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaDHSuDung = table.Column<int>(type: "int", nullable: true),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauThuCus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YeuCauThuCus_KhachHangs_MaKH",
                        column: x => x.MaKH,
                        principalTable: "KhachHangs",
                        principalColumn: "maKH",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AnhThuCus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    YeuCauThuCuId = table.Column<int>(type: "int", nullable: false),
                    TenLuu = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    LoaiTep = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnhThuCus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnhThuCus_YeuCauThuCus_YeuCauThuCuId",
                        column: x => x.YeuCauThuCuId,
                        principalTable: "YeuCauThuCus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnhThuCus_YeuCauThuCuId",
                table: "AnhThuCus",
                column: "YeuCauThuCuId");

            migrationBuilder.CreateIndex(
                name: "IX_BangGiaThuCus_Hang_TinhTrang",
                table: "BangGiaThuCus",
                columns: new[] { "Hang", "TinhTrang" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauThuCus_MaKH_TaoLuc",
                table: "YeuCauThuCus",
                columns: new[] { "MaKH", "TaoLuc" });

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauThuCus_MaTra",
                table: "YeuCauThuCus",
                column: "MaTra",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauThuCus_MaVoucher",
                table: "YeuCauThuCus",
                column: "MaVoucher",
                unique: true,
                filter: "[MaVoucher] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnhThuCus");

            migrationBuilder.DropTable(
                name: "BangGiaThuCus");

            migrationBuilder.DropTable(
                name: "YeuCauThuCus");
        }
    }
}
