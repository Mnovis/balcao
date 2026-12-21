using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Lancamentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LANCAMENTOS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TIPO = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    DESCRICAO = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CATEGORIA = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    VALOR = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    VENCIMENTO = table.Column<DateOnly>(type: "date", nullable: false),
                    PAGO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CLIENTE_ID = table.Column<Guid>(type: "uuid", nullable: true),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LANCAMENTOS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_LANCAMENTOS_CLIENTES_CLIENTE_ID",
                        column: x => x.CLIENTE_ID,
                        principalTable: "CLIENTES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LANCAMENTOS_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LANCAMENTOS_CLIENTE_ID",
                table: "LANCAMENTOS",
                column: "CLIENTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_LANCAMENTOS_TENANT_ID_VENCIMENTO",
                table: "LANCAMENTOS",
                columns: new[] { "TENANT_ID", "VENCIMENTO" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LANCAMENTOS");
        }
    }
}
