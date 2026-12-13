using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddBankWebhookTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "canHoanTien",
                table: "DonHangs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "canXuLyThanhToan",
                table: "DonHangs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "GiaoDichNganHang",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaGiaoDich = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaDH = table.Column<int>(type: "int", nullable: true),
                    SoTien = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TrangThaiXuLy = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GhiChuXuLy = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ThoiGianGiaoDich = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NhanLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DaXuLyThuCong = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaoDichNganHang", x => x.Id);
                    table.CheckConstraint("CK_GiaoDichNganHang_SoTien", "[SoTien] > 0");
                    table.CheckConstraint("CK_GiaoDichNganHang_TrangThaiXuLy", "[TrangThaiXuLy] IN (N'DaKhop', N'CanHoanTien', N'CanXuLyTay', N'KhongKhopDon')");
                    table.ForeignKey(
                        name: "FK_GiaoDichNganHang_DonHangs_MaDH",
                        column: x => x.MaDH,
                        principalTable: "DonHangs",
                        principalColumn: "maDH",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDichNganHang_MaDH",
                table: "GiaoDichNganHang",
                column: "MaDH");

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDichNganHang_MaGiaoDich",
                table: "GiaoDichNganHang",
                column: "MaGiaoDich",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GiaoDichNganHang_TrangThaiXuLy_DaXuLyThuCong",
                table: "GiaoDichNganHang",
                columns: new[] { "TrangThaiXuLy", "DaXuLyThuCong" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GiaoDichNganHang");

            migrationBuilder.DropColumn(
                name: "canHoanTien",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "canXuLyThanhToan",
                table: "DonHangs");
        }
    }
}
