using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace computerChip.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConsumoWattsYSoloOnline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "consumoWatts",
                table: "productos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<sbyte>(
                name: "soloOnline",
                table: "productos",
                type: "tinyint",
                nullable: false,
                defaultValue: (sbyte)0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "consumoWatts",
                table: "productos");

            migrationBuilder.DropColumn(
                name: "soloOnline",
                table: "productos");
        }
    }
}
