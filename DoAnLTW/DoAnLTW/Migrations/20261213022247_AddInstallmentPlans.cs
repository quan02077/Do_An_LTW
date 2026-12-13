using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddInstallmentPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GoiTraGops",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoThang = table.Column<int>(type: "int", nullable: false),
                    LaiSuatNamPhanTram = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    PhiPhanTram = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    KichHoat = table.Column<bool>(type: "bit", nullable: false),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoiTraGops", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GoiTraGops_SoThang",
                table: "GoiTraGops",
                column: "SoThang",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GoiTraGops");
        }
    }
}
