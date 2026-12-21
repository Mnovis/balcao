using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Mensalidades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MENSALIDADE_ID",
                table: "LANCAMENTOS",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MENSALIDADES",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    CLIENTE_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    DESCRICAO = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    VALOR = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    DIA_VENCIMENTO = table.Column<int>(type: "integer", nullable: false),
                    ATIVA = table.Column<bool>(type: "boolean", nullable: false),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MENSALIDADES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_MENSALIDADES_CLIENTES_CLIENTE_ID",
                        column: x => x.CLIENTE_ID,
                        principalTable: "CLIENTES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MENSALIDADES_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LANCAMENTOS_MENSALIDADE_ID_VENCIMENTO",
                table: "LANCAMENTOS",
                columns: new[] { "MENSALIDADE_ID", "VENCIMENTO" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MENSALIDADES_CLIENTE_ID",
                table: "MENSALIDADES",
                column: "CLIENTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_MENSALIDADES_TENANT_ID",
                table: "MENSALIDADES",
                column: "TENANT_ID");

            migrationBuilder.AddForeignKey(
                name: "FK_LANCAMENTOS_MENSALIDADES_MENSALIDADE_ID",
                table: "LANCAMENTOS",
                column: "MENSALIDADE_ID",
                principalTable: "MENSALIDADES",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LANCAMENTOS_MENSALIDADES_MENSALIDADE_ID",
                table: "LANCAMENTOS");

            migrationBuilder.DropTable(
                name: "MENSALIDADES");

            migrationBuilder.DropIndex(
                name: "IX_LANCAMENTOS_MENSALIDADE_ID_VENCIMENTO",
                table: "LANCAMENTOS");

            migrationBuilder.DropColumn(
                name: "MENSALIDADE_ID",
                table: "LANCAMENTOS");
        }
    }
}
