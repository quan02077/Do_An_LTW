using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewsAndWishlist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DanhGias",
                columns: table => new
                {
                    maDG = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    maTui = table.Column<int>(type: "int", nullable: false),
                    maKH = table.Column<int>(type: "int", nullable: false),
                    soSao = table.Column<int>(type: "int", nullable: false),
                    noiDung = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ngayTao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhGias", x => x.maDG);
                    table.CheckConstraint("CK_DanhGia_soSao", "[soSao] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_DanhGias_KhachHangs_maKH",
                        column: x => x.maKH,
                        principalTable: "KhachHangs",
                        principalColumn: "maKH",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DanhGias_TuiXachs_maTui",
                        column: x => x.maTui,
                        principalTable: "TuiXachs",
                        principalColumn: "maTui",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "YeuThichs",
                columns: table => new
                {
                    maKH = table.Column<int>(type: "int", nullable: false),
                    maTui = table.Column<int>(type: "int", nullable: false),
                    ngayThem = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuThichs", x => new { x.maKH, x.maTui });
                    table.ForeignKey(
                        name: "FK_YeuThichs_KhachHangs_maKH",
                        column: x => x.maKH,
                        principalTable: "KhachHangs",
                        principalColumn: "maKH",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_YeuThichs_TuiXachs_maTui",
                        column: x => x.maTui,
                        principalTable: "TuiXachs",
                        principalColumn: "maTui",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DanhGias_maKH_maTui",
                table: "DanhGias",
                columns: new[] { "maKH", "maTui" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DanhGias_maTui",
                table: "DanhGias",
                column: "maTui");

            migrationBuilder.CreateIndex(
                name: "IX_YeuThichs_maTui",
                table: "YeuThichs",
                column: "maTui");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DanhGias");

            migrationBuilder.DropTable(
                name: "YeuThichs");
        }
    }
}
