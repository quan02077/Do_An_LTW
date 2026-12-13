using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddGiftAndScheduledDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "anGiaTrenPhieu",
                table: "DonHangs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "goiQua",
                table: "DonHangs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "khungGioGiao",
                table: "DonHangs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "laQuaTang",
                table: "DonHangs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "loiNhanThiep",
                table: "DonHangs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ngayHenGiao",
                table: "DonHangs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "phiGoiQua",
                table: "DonHangs",
                type: "decimal(15,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_DonHang_khungGioGiao",
                table: "DonHangs",
                sql: "[khungGioGiao] IS NULL OR [khungGioGiao] IN (N'08-12', N'13-17', N'18-21')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DonHang_phiGoiQua",
                table: "DonHangs",
                sql: "[phiGoiQua] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_DonHang_khungGioGiao",
                table: "DonHangs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DonHang_phiGoiQua",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "anGiaTrenPhieu",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "goiQua",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "khungGioGiao",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "laQuaTang",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "loiNhanThiep",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "ngayHenGiao",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "phiGoiQua",
                table: "DonHangs");
        }
    }
}
