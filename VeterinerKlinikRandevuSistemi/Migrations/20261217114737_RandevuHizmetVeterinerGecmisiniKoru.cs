using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class RandevuHizmetVeterinerGecmisiniKoru : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_Hizmetler_HizmetId",
                table: "Randevular");

            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_Veterinerler_VeterinerId",
                table: "Randevular");

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_Hizmetler_HizmetId",
                table: "Randevular",
                column: "HizmetId",
                principalTable: "Hizmetler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_Veterinerler_VeterinerId",
                table: "Randevular",
                column: "VeterinerId",
                principalTable: "Veterinerler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_Hizmetler_HizmetId",
                table: "Randevular");

            migrationBuilder.DropForeignKey(
                name: "FK_Randevular_Veterinerler_VeterinerId",
                table: "Randevular");

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_Hizmetler_HizmetId",
                table: "Randevular",
                column: "HizmetId",
                principalTable: "Hizmetler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Randevular_Veterinerler_VeterinerId",
                table: "Randevular",
                column: "VeterinerId",
                principalTable: "Veterinerler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
