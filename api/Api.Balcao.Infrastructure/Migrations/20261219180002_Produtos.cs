using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Produtos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PRODUTOS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    SKU = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PRECO = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    CUSTO = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    UNIDADE = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ESTOQUE_MINIMO = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    CONTROLA_ESTOQUE = table.Column<bool>(type: "boolean", nullable: false),
                    ATIVO = table.Column<bool>(type: "boolean", nullable: false),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PRODUTOS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_PRODUTOS_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PRODUTOS_TENANT_ID_NOME",
                table: "PRODUTOS",
                columns: new[] { "TENANT_ID", "NOME" });

            migrationBuilder.CreateIndex(
                name: "IX_PRODUTOS_TENANT_ID_SKU",
                table: "PRODUTOS",
                columns: new[] { "TENANT_ID", "SKU" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PRODUTOS");
        }
    }
}
