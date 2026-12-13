using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomDesignRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "YeuCauThietKes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKH = table.Column<int>(type: "int", nullable: false),
                    LoaiTui = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MauSac = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ChatLieu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NganSach = table.Column<decimal>(type: "decimal(15,2)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GiaBao = table.Column<decimal>(type: "decimal(15,2)", nullable: true),
                    PhanHoi = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CapNhatLuc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauThietKes", x => x.Id);
                    table.CheckConstraint("CK_YeuCauThietKe_NganSach", "[NganSach] > 0");
                    table.ForeignKey(
                        name: "FK_YeuCauThietKes_KhachHangs_MaKH",
                        column: x => x.MaKH,
                        principalTable: "KhachHangs",
                        principalColumn: "maKH",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AnhThamKhaoThietKes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    YeuCauThietKeId = table.Column<int>(type: "int", nullable: false),
                    TenLuu = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    LoaiTep = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnhThamKhaoThietKes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnhThamKhaoThietKes_YeuCauThietKes_YeuCauThietKeId",
                        column: x => x.YeuCauThietKeId,
                        principalTable: "YeuCauThietKes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnhThamKhaoThietKes_YeuCauThietKeId",
                table: "AnhThamKhaoThietKes",
                column: "YeuCauThietKeId");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauThietKes_MaKH_TaoLuc",
                table: "YeuCauThietKes",
                columns: new[] { "MaKH", "TaoLuc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnhThamKhaoThietKes");

            migrationBuilder.DropTable(
                name: "YeuCauThietKes");
        }
    }
}
