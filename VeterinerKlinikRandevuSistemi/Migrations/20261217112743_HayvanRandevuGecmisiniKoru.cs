using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class HayvanRandevuGecmisiniKoru : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_Hayvanlar_HayvanId",
                table: "Randevular");

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_Hayvanlar_HayvanId",
                table: "Randevular",
                column: "HayvanId",
                principalTable: "Hayvanlar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_Hayvanlar_HayvanId",
                table: "Randevular");

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_Hayvanlar_HayvanId",
                table: "Randevular",
                column: "HayvanId",
                principalTable: "Hayvanlar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
