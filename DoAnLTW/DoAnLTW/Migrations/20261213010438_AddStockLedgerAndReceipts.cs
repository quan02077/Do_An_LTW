using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddStockLedgerAndReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LichSuTonKhos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaTui = table.Column<int>(type: "int", nullable: false),
                    Loai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SoLuongThayDoi = table.Column<int>(type: "int", nullable: false),
                    TonSau = table.Column<int>(type: "int", nullable: false),
                    MaDH = table.Column<int>(type: "int", nullable: true),
                    ThamChieu = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    NguoiThucHienId = table.Column<int>(type: "int", nullable: true),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuTonKhos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LichSuTonKhos_DonHangs_MaDH",
                        column: x => x.MaDH,
                        principalTable: "DonHangs",
                        principalColumn: "maDH",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichSuTonKhos_TaiKhoans_NguoiThucHienId",
                        column: x => x.NguoiThucHienId,
                        principalTable: "TaiKhoans",
                        principalColumn: "maTK",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LichSuTonKhos_TuiXachs_MaTui",
                        column: x => x.MaTui,
                        principalTable: "TuiXachs",
                        principalColumn: "maTui",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PhieuNhapKhos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaYeuCau = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiThucHienId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhieuNhapKhos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhieuNhapKhos_TaiKhoans_NguoiThucHienId",
                        column: x => x.NguoiThucHienId,
                        principalTable: "TaiKhoans",
                        principalColumn: "maTK",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "DongPhieuNhapKhos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhieuNhapKhoId = table.Column<long>(type: "bigint", nullable: false),
                    MaTui = table.Column<int>(type: "int", nullable: false),
                    SoLuong = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DongPhieuNhapKhos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DongPhieuNhapKhos_PhieuNhapKhos_PhieuNhapKhoId",
                        column: x => x.PhieuNhapKhoId,
                        principalTable: "PhieuNhapKhos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DongPhieuNhapKhos_TuiXachs_MaTui",
                        column: x => x.MaTui,
                        principalTable: "TuiXachs",
                        principalColumn: "maTui",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DongPhieuNhapKhos_MaTui",
                table: "DongPhieuNhapKhos",
                column: "MaTui");

            migrationBuilder.CreateIndex(
                name: "IX_DongPhieuNhapKhos_PhieuNhapKhoId_MaTui",
                table: "DongPhieuNhapKhos",
                columns: new[] { "PhieuNhapKhoId", "MaTui" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTonKhos_MaDH",
                table: "LichSuTonKhos",
                column: "MaDH");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTonKhos_MaTui_TaoLuc",
                table: "LichSuTonKhos",
                columns: new[] { "MaTui", "TaoLuc" });

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTonKhos_NguoiThucHienId",
                table: "LichSuTonKhos",
                column: "NguoiThucHienId");

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhapKhos_MaYeuCau",
                table: "PhieuNhapKhos",
                column: "MaYeuCau",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhieuNhapKhos_NguoiThucHienId",
                table: "PhieuNhapKhos",
                column: "NguoiThucHienId");
            migrationBuilder.Sql("""
                INSERT INTO [LichSuTonKhos] ([MaTui], [Loai], [SoLuongThayDoi], [TonSau], [ThamChieu], [TaoLuc])
                SELECT [maTui], N'Đầu kỳ', [soLuong], [soLuong], N'Migration AddStockLedgerAndReceipts', SYSUTCDATETIME()
                FROM [TuiXachs]
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DongPhieuNhapKhos");

            migrationBuilder.DropTable(
                name: "LichSuTonKhos");

            migrationBuilder.DropTable(
                name: "PhieuNhapKhos");
        }
    }
}
