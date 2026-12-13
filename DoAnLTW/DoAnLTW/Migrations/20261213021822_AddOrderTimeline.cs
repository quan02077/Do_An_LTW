using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderTimeline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DonHangLichSus",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaDH = table.Column<int>(type: "int", nullable: false),
                    Loai = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NguoiThucHienId = table.Column<int>(type: "int", nullable: true),
                    NguonThucHien = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonHangLichSus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DonHangLichSus_DonHangs_MaDH",
                        column: x => x.MaDH,
                        principalTable: "DonHangs",
                        principalColumn: "maDH",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DonHangLichSus_MaDH_TaoLuc",
                table: "DonHangLichSus",
                columns: new[] { "MaDH", "TaoLuc" });
            // đơn có sẵn: dựng mốc "Đặt hàng" và trạng thái hiện tại để dòng thời gian không trống
            migrationBuilder.Sql(@"
INSERT INTO [DonHangLichSus] ([MaDH], [Loai], [GhiChu], [NguonThucHien], [TaoLuc])
SELECT [maDH], N'Đặt hàng', NULL, N'Hệ thống', DATEADD(HOUR, -7, [ngayDat]) FROM [DonHangs];
INSERT INTO [DonHangLichSus] ([MaDH], [Loai], [GhiChu], [NguonThucHien], [TaoLuc])
SELECT [maDH], [trangThai], N'Dữ liệu trước khi có dòng thời gian', N'Hệ thống', DATEADD(HOUR, -7, [ngayDat])
FROM [DonHangs] WHERE [trangThai] IN (N'Đang giao', N'Hoàn tất', N'Đã hủy');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DonHangLichSus");
        }
    }
}
