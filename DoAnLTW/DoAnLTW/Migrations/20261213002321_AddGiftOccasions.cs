using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddGiftOccasions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DipTangs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ten = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DipTangs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TuiXachDipTang",
                columns: table => new
                {
                    DipTangId = table.Column<int>(type: "int", nullable: false),
                    MaTui = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TuiXachDipTang", x => new { x.DipTangId, x.MaTui });
                    table.ForeignKey(
                        name: "FK_TuiXachDipTang_DipTangs_DipTangId",
                        column: x => x.DipTangId,
                        principalTable: "DipTangs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TuiXachDipTang_TuiXachs_MaTui",
                        column: x => x.MaTui,
                        principalTable: "TuiXachs",
                        principalColumn: "maTui",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DipTangs_Slug",
                table: "DipTangs",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TuiXachDipTang_MaTui",
                table: "TuiXachDipTang",
                column: "MaTui");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TuiXachDipTang");

            migrationBuilder.DropTable(
                name: "DipTangs");
        }
    }
}

