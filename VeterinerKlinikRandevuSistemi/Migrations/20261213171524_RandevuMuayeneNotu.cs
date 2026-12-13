using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikRandevuSistemi.Migrations
{
    /// <inheritdoc />
    public partial class RandevuMuayeneNotu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MuayeneNotu",
                table: "Randevular",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MuayeneNotu",
                table: "Randevular");
        }
    }
}
