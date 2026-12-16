using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class DropApiCacheAndNgayLe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiCache");

            migrationBuilder.DropTable(
                name: "NgayLeCache");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiCache",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DuLieu = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    HetHanLuc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Khoa = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    KichThuoc = table.Column<int>(type: "int", nullable: false),
                    LanTruyCapCuoi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Nguon = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiCache", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NgayLeCache",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    NguonDuLieu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Ten = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NgayLeCache", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiCache_Khoa",
                table: "ApiCache",
                column: "Khoa",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApiCache_Nguon_HetHanLuc",
                table: "ApiCache",
                columns: new[] { "Nguon", "HetHanLuc" });

            migrationBuilder.CreateIndex(
                name: "IX_ApiCache_Nguon_LanTruyCapCuoi",
                table: "ApiCache",
                columns: new[] { "Nguon", "LanTruyCapCuoi" });

            migrationBuilder.CreateIndex(
                name: "IX_NgayLeCache_Nam",
                table: "NgayLeCache",
                column: "Nam");

            migrationBuilder.CreateIndex(
                name: "IX_NgayLeCache_Ngay_Ten",
                table: "NgayLeCache",
                columns: new[] { "Ngay", "Ten" },
                unique: true);
        }
    }
}
