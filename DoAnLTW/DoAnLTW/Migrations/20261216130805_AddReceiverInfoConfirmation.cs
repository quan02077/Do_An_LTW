using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddReceiverInfoConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "XacNhanThongTinLuc",
                table: "DonHangs",
                type: "datetime2",
                nullable: true);
            migrationBuilder.Sql("UPDATE [DonHangs] SET [XacNhanThongTinLuc] = [ngayDat] WHERE [XacNhanThongTinLuc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "XacNhanThongTinLuc",
                table: "DonHangs");
        }
    }
}
