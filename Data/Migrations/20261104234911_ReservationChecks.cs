using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MSMultilider.Propiedades.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReservationChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_reserva_estado",
                table: "catalog_reservas",
                sql: "([Estado] IN ('Retenida','Confirmada') AND [Vigente]=1) OR ([Estado] IN ('Liberada','Vencida') AND [Vigente]=0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_reserva_snapshot",
                table: "catalog_reservas",
                sql: "[FencingToken]>0 AND [PrecioVenta]>=0 AND [Moneda] IN ('BOB','USD') AND [Origin]='comercial'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_reserva_estado",
                table: "catalog_reservas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_reserva_snapshot",
                table: "catalog_reservas");
        }
    }
}
