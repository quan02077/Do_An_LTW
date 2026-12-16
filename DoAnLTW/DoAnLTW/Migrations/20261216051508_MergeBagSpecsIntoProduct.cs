using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class MergeBagSpecsIntoProduct : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CaoCm",
                table: "TuiXachs",
                type: "decimal(8,1)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ChatLieu",
                table: "TuiXachs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MauSac",
                table: "TuiXachs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RongCm",
                table: "TuiXachs",
                type: "decimal(8,1)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SauCm",
                table: "TuiXachs",
                type: "decimal(8,1)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TrongLuongGram",
                table: "TuiXachs",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE p SET p.ChatLieu = s.ChatLieu, p.MauSac = s.MauSac, p.RongCm = s.RongCm,
                    p.CaoCm = s.CaoCm, p.SauCm = s.SauCm, p.TrongLuongGram = s.TrongLuongGram
                FROM TuiXachs AS p INNER JOIN ThongSoTuis AS s ON s.MaTui = p.maTui;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_TuiXach_Cao",
                table: "TuiXachs",
                sql: "[CaoCm] IS NULL OR [CaoCm] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TuiXach_Rong",
                table: "TuiXachs",
                sql: "[RongCm] IS NULL OR [RongCm] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TuiXach_Sau",
                table: "TuiXachs",
                sql: "[SauCm] IS NULL OR [SauCm] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_TuiXach_TrongLuong",
                table: "TuiXachs",
                sql: "[TrongLuongGram] IS NULL OR [TrongLuongGram] > 0");
            migrationBuilder.DropTable(name: "ThongSoTuis");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_TuiXach_Cao",
                table: "TuiXachs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TuiXach_Rong",
                table: "TuiXachs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TuiXach_Sau",
                table: "TuiXachs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TuiXach_TrongLuong",
                table: "TuiXachs");

            migrationBuilder.CreateTable(
                name: "ThongSoTuis",
                columns: table => new
                {
                    MaTui = table.Column<int>(type: "int", nullable: false),
                    CaoCm = table.Column<decimal>(type: "decimal(8,1)", nullable: true),
                    ChatLieu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MauSac = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    RongCm = table.Column<decimal>(type: "decimal(8,1)", nullable: true),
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

            migrationBuilder.Sql("""
                INSERT INTO ThongSoTuis (MaTui, ChatLieu, MauSac, RongCm, CaoCm, SauCm, TrongLuongGram)
                SELECT maTui, ChatLieu, MauSac, RongCm, CaoCm, SauCm, TrongLuongGram
                FROM TuiXachs
                WHERE ChatLieu IS NOT NULL OR MauSac IS NOT NULL OR RongCm IS NOT NULL
                   OR CaoCm IS NOT NULL OR SauCm IS NOT NULL OR TrongLuongGram IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "CaoCm",
                table: "TuiXachs");

            migrationBuilder.DropColumn(
                name: "ChatLieu",
                table: "TuiXachs");

            migrationBuilder.DropColumn(
                name: "MauSac",
                table: "TuiXachs");

            migrationBuilder.DropColumn(
                name: "RongCm",
                table: "TuiXachs");

            migrationBuilder.DropColumn(
                name: "SauCm",
                table: "TuiXachs");

            migrationBuilder.DropColumn(
                name: "TrongLuongGram",
                table: "TuiXachs");

        }
    }
}
