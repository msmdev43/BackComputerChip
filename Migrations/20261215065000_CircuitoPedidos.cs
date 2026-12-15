using Microsoft.EntityFrameworkCore.Migrations;

namespace computerChip.Migrations;

public partial class CircuitoPedidos : Migration
{
    protected override void Up(MigrationBuilder m)
    {
            m.AddColumn<string>("pago_referencia", "pedidos", type: "varchar(48)", maxLength: 48, nullable: true);
            m.AddColumn<string>("pago_id", "pedidos", type: "varchar(32)", maxLength: 32, nullable: true);
            m.AddColumn<System.DateTime>("pago_expira_utc", "pedidos", type: "datetime(6)", nullable: true);
            m.AddColumn<string>("pago_url", "pedidos", type: "varchar(2048)", maxLength: 2048, nullable: true);
            m.AddColumn<string>("pago_revision", "pedidos", type: "varchar(32)", maxLength: 32, nullable: true);
            m.AddColumn<string>("solicitud_cancelacion", "pedidos", type: "varchar(32)", maxLength: 32, nullable: true);
            m.AddColumn<string>("seguimiento", "pedidos", type: "varchar(180)", maxLength: 180, nullable: true);
    }

    protected override void Down(MigrationBuilder m)
    {
            m.DropColumn("pago_referencia", "pedidos");
            m.DropColumn("pago_id", "pedidos");
            m.DropColumn("pago_expira_utc", "pedidos");
            m.DropColumn("pago_url", "pedidos");
            m.DropColumn("pago_revision", "pedidos");
            m.DropColumn("solicitud_cancelacion", "pedidos");
            m.DropColumn("seguimiento", "pedidos");
    }
}
