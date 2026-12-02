using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddNgayLeCache : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NgayLeCache",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    Ten = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    NguonDuLieu = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NgayLeCache", x => x.Id);
                });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NgayLeCache");
        }
    }
}
