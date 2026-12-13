using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddBagWarrantySerials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SerialTuis",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaSerial = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    MaTui = table.Column<int>(type: "int", nullable: false),
                    MaDH = table.Column<int>(type: "int", nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    NgayBan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HanBaoHanh = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SerialTuis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SerialTuis_DonHangs_MaDH",
                        column: x => x.MaDH,
                        principalTable: "DonHangs",
                        principalColumn: "maDH",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SerialTuis_TuiXachs_MaTui",
                        column: x => x.MaTui,
                        principalTable: "TuiXachs",
                        principalColumn: "maTui",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SerialTuis_MaDH_MaTui_ThuTu",
                table: "SerialTuis",
                columns: new[] { "MaDH", "MaTui", "ThuTu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SerialTuis_MaSerial",
                table: "SerialTuis",
                column: "MaSerial",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SerialTuis_MaTui",
                table: "SerialTuis",
                column: "MaTui");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SerialTuis");
        }
    }
}
