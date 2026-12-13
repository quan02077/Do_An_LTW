using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddPromotionUsageLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DonToiThieu",
                table: "KhuyenMais",
                type: "decimal(15,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GioiHanMoiNguoi",
                table: "KhuyenMais",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TongLuotToiDa",
                table: "KhuyenMais",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "KhuyenMaiSuDungs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKH = table.Column<int>(type: "int", nullable: false),
                    MaKM = table.Column<int>(type: "int", nullable: false),
                    MaGiamGia = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaDH = table.Column<int>(type: "int", nullable: false),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhuyenMaiSuDungs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KhuyenMaiSuDungs_DonHangs_MaDH",
                        column: x => x.MaDH,
                        principalTable: "DonHangs",
                        principalColumn: "maDH",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KhuyenMaiSuDungs_KhachHangs_MaKH",
                        column: x => x.MaKH,
                        principalTable: "KhachHangs",
                        principalColumn: "maKH",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KhuyenMaiSuDungs_KhuyenMais_MaKM",
                        column: x => x.MaKM,
                        principalTable: "KhuyenMais",
                        principalColumn: "maKM",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KhuyenMaiSuDungs_MaDH",
                table: "KhuyenMaiSuDungs",
                column: "MaDH");

            migrationBuilder.CreateIndex(
                name: "IX_KhuyenMaiSuDungs_MaKH_MaGiamGia_MaDH",
                table: "KhuyenMaiSuDungs",
                columns: new[] { "MaKH", "MaGiamGia", "MaDH" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KhuyenMaiSuDungs_MaKM",
                table: "KhuyenMaiSuDungs",
                column: "MaKM");
            // lượt dùng của các đơn đang hiệu lực trước migration: mỗi (khách, mã, đơn) một dòng để giới hạn mới tính đúng
            migrationBuilder.Sql(@"
INSERT INTO [KhuyenMaiSuDungs] ([MaKH], [MaKM], [MaGiamGia], [MaDH], [TaoLuc])
SELECT d.[maKH], k.[maKM], k.[maGiamGia], d.[maDH], SYSUTCDATETIME()
FROM [DonHangs] d
JOIN [KhuyenMais] k ON k.[maGiamGia] = d.[maGiamGia]
WHERE d.[trangThai] <> N'Đã hủy' AND k.[maGiamGia] IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KhuyenMaiSuDungs");

            migrationBuilder.DropColumn(
                name: "DonToiThieu",
                table: "KhuyenMais");

            migrationBuilder.DropColumn(
                name: "GioiHanMoiNguoi",
                table: "KhuyenMais");

            migrationBuilder.DropColumn(
                name: "TongLuotToiDa",
                table: "KhuyenMais");
        }
    }
}
