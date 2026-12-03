using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddBannerAnhCache : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BannerAnhCache",
                columns: table => new
                {
                    Hash = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    TuKhoa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DuLieu = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreditUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BannerAnhCache", x => x.Hash);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BannerAnhCache");
        }
    }
}
