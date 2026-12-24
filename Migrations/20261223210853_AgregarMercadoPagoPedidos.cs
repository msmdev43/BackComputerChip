using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace computerChip.Migrations
{
    /// <inheritdoc />
    public partial class AgregarMercadoPagoPedidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mercadoPagoPedido",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    PedidoId = table.Column<int>(type: "int", nullable: false),
                    PreferenciaId = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, collation: "utf8mb4_unicode_ci"),
                    PaymentId = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true, collation: "utf8mb4_unicode_ci"),
                    ExternalReference = table.Column<string>(type: "varchar(48)", maxLength: 48, nullable: false, collation: "utf8mb4_unicode_ci"),
                    Estado = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false, collation: "utf8mb4_unicode_ci"),
                    EstadoDetalle = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true, collation: "utf8mb4_unicode_ci"),
                    Monto = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Moneda = table.Column<string>(type: "varchar(3)", maxLength: 3, nullable: false, collation: "utf8mb4_unicode_ci"),
                    InitPoint = table.Column<string>(type: "varchar(2048)", maxLength: 2048, nullable: true, collation: "utf8mb4_unicode_ci"),
                    SandboxInitPoint = table.Column<string>(type: "varchar(2048)", maxLength: 2048, nullable: true, collation: "utf8mb4_unicode_ci"),
                    FechaCreacion = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    FechaAprobacion = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mercadoPagoPedido", x => x.Id);
                    table.ForeignKey(
                        name: "FK_mercadoPagoPedido_pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "pedidos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("Relational:Collation", "utf8mb4_unicode_ci");

            migrationBuilder.CreateIndex(
                name: "IX_mercadoPagoPedido_ExternalReference",
                table: "mercadoPagoPedido",
                column: "ExternalReference");

            migrationBuilder.CreateIndex(
                name: "IX_mercadoPagoPedido_PaymentId",
                table: "mercadoPagoPedido",
                column: "PaymentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_mercadoPagoPedido_PedidoId",
                table: "mercadoPagoPedido",
                column: "PedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_mercadoPagoPedido_PreferenciaId",
                table: "mercadoPagoPedido",
                column: "PreferenciaId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mercadoPagoPedido");
        }
    }
}
