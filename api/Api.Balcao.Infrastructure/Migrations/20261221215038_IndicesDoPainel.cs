using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IndicesDoPainel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_LANCAMENTOS_TENANT_ID_PAGO_EM",
                table: "LANCAMENTOS",
                columns: new[] { "TENANT_ID", "PAGO_EM" });

            migrationBuilder.CreateIndex(
                name: "IX_CLIENTES_TENANT_ID_DATA_CADASTRO",
                table: "CLIENTES",
                columns: new[] { "TENANT_ID", "DATA_CADASTRO" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LANCAMENTOS_TENANT_ID_PAGO_EM",
                table: "LANCAMENTOS");

            migrationBuilder.DropIndex(
                name: "IX_CLIENTES_TENANT_ID_DATA_CADASTRO",
                table: "CLIENTES");
        }
    }
}
