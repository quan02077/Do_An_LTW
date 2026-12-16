using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddAddressConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "XacNhanDiaChiLuc",
                table: "DonHangs",
                type: "datetime2",
                nullable: true);
            migrationBuilder.Sql("UPDATE [DonHangs] SET [XacNhanDiaChiLuc] = [ngayDat] WHERE [XacNhanDiaChiLuc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "XacNhanDiaChiLuc",
                table: "DonHangs");
        }
    }
}
