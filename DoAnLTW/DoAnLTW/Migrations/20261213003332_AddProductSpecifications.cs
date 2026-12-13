using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddProductSpecifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ThongSoTuis",
                columns: table => new
                {
                    MaTui = table.Column<int>(type: "int", nullable: false),
                    ChatLieu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MauSac = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    RongCm = table.Column<decimal>(type: "decimal(8,1)", nullable: true),
                    CaoCm = table.Column<decimal>(type: "decimal(8,1)", nullable: true),
                    SauCm = table.Column<decimal>(type: "decimal(8,1)", nullable: true),
                    TrongLuongGram = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongSoTuis", x => x.MaTui);
                    table.CheckConstraint("CK_ThongSoTui_Cao", "[CaoCm] IS NULL OR [CaoCm] > 0");
                    table.CheckConstraint("CK_ThongSoTui_Rong", "[RongCm] IS NULL OR [RongCm] > 0");
                    table.CheckConstraint("CK_ThongSoTui_Sau", "[SauCm] IS NULL OR [SauCm] > 0");
                    table.CheckConstraint("CK_ThongSoTui_TrongLuong", "[TrongLuongGram] IS NULL OR [TrongLuongGram] > 0");
                    table.ForeignKey(
                        name: "FK_ThongSoTuis_TuiXachs_MaTui",
                        column: x => x.MaTui,
                        principalTable: "TuiXachs",
                        principalColumn: "maTui",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThongSoTuis");
        }
    }
}
