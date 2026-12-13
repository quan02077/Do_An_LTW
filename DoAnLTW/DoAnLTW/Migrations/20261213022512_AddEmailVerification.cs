using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EmailDaXacMinh",
                table: "TaiKhoans",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "MaXacMinhEmails",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaTK = table.Column<int>(type: "int", nullable: false),
                    MaBam = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Muoi = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    HetHan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SoLanThu = table.Column<int>(type: "int", nullable: false),
                    DaDung = table.Column<bool>(type: "bit", nullable: false),
                    GuiLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaXacMinhEmails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaXacMinhEmails_TaiKhoans_MaTK",
                        column: x => x.MaTK,
                        principalTable: "TaiKhoans",
                        principalColumn: "maTK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NhatKyEmails",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Loai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NguoiNhan = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Luc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKyEmails", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaXacMinhEmails_MaTK",
                table: "MaXacMinhEmails",
                column: "MaTK",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyEmails_Luc",
                table: "NhatKyEmails",
                column: "Luc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaXacMinhEmails");

            migrationBuilder.DropTable(
                name: "NhatKyEmails");

            migrationBuilder.DropColumn(
                name: "EmailDaXacMinh",
                table: "TaiKhoans");
        }
    }
}
