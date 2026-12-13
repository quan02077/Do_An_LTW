using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddRegionalShippingFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "khuVucGiao",
                table: "DonHangs",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "phiVanChuyen",
                table: "DonHangs",
                type: "decimal(15,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "thoiGianGiaoDuKien",
                table: "DonHangs",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PhiVanChuyenKhuVuc",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKhuVuc = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TenKhuVuc = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    TinhThanh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    QuanHuyen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PhiShip = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    NguongMienPhi = table.Column<decimal>(type: "decimal(15,2)", nullable: true),
                    ThoiGianGiaoDuKien = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    HoatDong = table.Column<bool>(type: "bit", nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhiVanChuyenKhuVuc", x => x.Id);
                    table.CheckConstraint("CK_PhiVanChuyenKhuVuc_NguongMienPhi", "[NguongMienPhi] IS NULL OR [NguongMienPhi] >= 0");
                    table.CheckConstraint("CK_PhiVanChuyenKhuVuc_PhiShip", "[PhiShip] >= 0");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_DonHang_phiVanChuyen",
                table: "DonHangs",
                sql: "[phiVanChuyen] >= 0");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PhiVanChuyenKhuVuc");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DonHang_phiVanChuyen",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "khuVucGiao",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "phiVanChuyen",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "thoiGianGiaoDuKien",
                table: "DonHangs");
        }
    }
}
