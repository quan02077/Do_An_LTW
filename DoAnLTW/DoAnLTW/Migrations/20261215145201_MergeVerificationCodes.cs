using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoAnLTW.Migrations
{
    /// <inheritdoc />
    public partial class MergeVerificationCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaXacThucs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaTK = table.Column<int>(type: "int", nullable: false),
                    Loai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaBam = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Muoi = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HetHan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SoLanThu = table.Column<int>(type: "int", nullable: false),
                    DaDungLuc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaXacThucs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaXacThucs_TaiKhoans_MaTK",
                        column: x => x.MaTK,
                        principalTable: "TaiKhoans",
                        principalColumn: "maTK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO MaXacThucs (MaTK, Loai, MaBam, Muoi, TaoLuc, HetHan, SoLanThu, DaDungLuc)
                SELECT MaTK, N'XacMinhEmail', MaBam, Muoi, GuiLuc, HetHan, SoLanThu,
                       CASE WHEN DaDung = 1 THEN GuiLuc ELSE NULL END
                FROM MaXacMinhEmails;
                INSERT INTO MaXacThucs (MaTK, Loai, MaBam, Muoi, TaoLuc, HetHan, SoLanThu, DaDungLuc)
                SELECT maTK, N'DatLaiMatKhau', TokenHash, NULL, TaoLuc, HetHan, 0, UsedAt
                FROM PasswordResetTokens;
                """);

            migrationBuilder.DropTable(
                name: "MaXacMinhEmails");

            migrationBuilder.DropTable(
                name: "PasswordResetTokens");

            migrationBuilder.CreateIndex(
                name: "IX_MaXacThucs_HetHan",
                table: "MaXacThucs",
                column: "HetHan");

            migrationBuilder.CreateIndex(
                name: "IX_MaXacThucs_MaBam",
                table: "MaXacThucs",
                column: "MaBam");

            migrationBuilder.CreateIndex(
                name: "IX_MaXacThucs_MaTK",
                table: "MaXacThucs",
                column: "MaTK",
                unique: true,
                filter: "[Loai] = 'XacMinhEmail'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaXacMinhEmails",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DaDung = table.Column<bool>(type: "bit", nullable: false),
                    GuiLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HetHan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MaBam = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    MaTK = table.Column<int>(type: "int", nullable: false),
                    Muoi = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SoLanThu = table.Column<int>(type: "int", nullable: false)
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
                name: "PasswordResetTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    maTK = table.Column<int>(type: "int", nullable: false),
                    HetHan = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TaoLuc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PasswordResetTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PasswordResetTokens_TaiKhoans_maTK",
                        column: x => x.maTK,
                        principalTable: "TaiKhoans",
                        principalColumn: "maTK",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO MaXacMinhEmails (MaTK, MaBam, Muoi, GuiLuc, HetHan, SoLanThu, DaDung)
                SELECT MaTK, MaBam, Muoi, TaoLuc, HetHan, SoLanThu,
                       CASE WHEN DaDungLuc IS NULL THEN 0 ELSE 1 END
                FROM MaXacThucs WHERE Loai = N'XacMinhEmail';
                INSERT INTO PasswordResetTokens (maTK, TokenHash, TaoLuc, HetHan, UsedAt)
                SELECT MaTK, MaBam, TaoLuc, HetHan, DaDungLuc
                FROM MaXacThucs WHERE Loai = N'DatLaiMatKhau';
                """);
            migrationBuilder.DropTable(name: "MaXacThucs");

            migrationBuilder.CreateIndex(
                name: "IX_MaXacMinhEmails_MaTK",
                table: "MaXacMinhEmails",
                column: "MaTK",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_HetHan",
                table: "PasswordResetTokens",
                column: "HetHan");

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_maTK",
                table: "PasswordResetTokens",
                column: "maTK");

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_TokenHash",
                table: "PasswordResetTokens",
                column: "TokenHash",
                unique: true);
        }
    }
}
