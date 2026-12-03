using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class ExtendBannerAnhCache : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "BannerAnhCache",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "image/jpeg");

            migrationBuilder.AddColumn<string>(
                name: "Khoa",
                table: "BannerAnhCache",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NguonAnh",
                table: "BannerAnhCache",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "pixabay");

            migrationBuilder.CreateIndex(
                name: "IX_BannerAnhCache_Khoa",
                table: "BannerAnhCache",
                column: "Khoa",
                unique: true,
                filter: "[Khoa] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BannerAnhCache_Khoa",
                table: "BannerAnhCache");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "BannerAnhCache");

            migrationBuilder.DropColumn(
                name: "Khoa",
                table: "BannerAnhCache");

            migrationBuilder.DropColumn(
                name: "NguonAnh",
                table: "BannerAnhCache");
        }
    }
}
