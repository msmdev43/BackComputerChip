using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace computerChip.Migrations
{
    /// <inheritdoc />
    public partial class UpdateMercadoPagoPedidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClaveIdempotencia",
                table: "mercadoPagoPedido",
                type: "varchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                collation: "utf8mb4_unicode_ci");

            migrationBuilder.CreateIndex(
                name: "IX_mercadoPagoPedido_ClaveIdempotencia",
                table: "mercadoPagoPedido",
                column: "ClaveIdempotencia",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_mercadoPagoPedido_ClaveIdempotencia",
                table: "mercadoPagoPedido");

            migrationBuilder.DropColumn(
                name: "ClaveIdempotencia",
                table: "mercadoPagoPedido");
        }
    }
}
