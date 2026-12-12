using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderPaymentStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ngayThanhToan",
                table: "DonHangs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "trangThaiThanhToan",
                table: "DonHangs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ChuaThanhToan");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DonHang_trangThaiThanhToan",
                table: "DonHangs",
                sql: "[trangThaiThanhToan] IN (N'ChuaThanhToan', N'ChoXacNhan', N'DaThanhToan')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_DonHang_trangThaiThanhToan",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "ngayThanhToan",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "trangThaiThanhToan",
                table: "DonHangs");
        }
    }
}
