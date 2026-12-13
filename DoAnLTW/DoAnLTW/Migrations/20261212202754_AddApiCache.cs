using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddApiCache : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiCache",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Khoa = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Nguon = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DuLieu = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HetHanLuc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LanTruyCapCuoi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KichThuoc = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiCache", x => x.Id);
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiCache");
        }
    }
}
