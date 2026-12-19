using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Pedidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PEDIDOS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TIPO = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    STATUS = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    CLIENTE_ID = table.Column<Guid>(type: "uuid", nullable: true),
                    OBSERVACOES = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DATA_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PEDIDOS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_PEDIDOS_CLIENTES_CLIENTE_ID",
                        column: x => x.CLIENTE_ID,
                        principalTable: "CLIENTES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PEDIDOS_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ITENS_PEDIDO",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    PEDIDO_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    PRODUTO_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    QUANTIDADE = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    PRECO_UNITARIO = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ITENS_PEDIDO", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ITENS_PEDIDO_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ITENS_PEDIDO_PEDIDOS_PEDIDO_ID",
                        column: x => x.PEDIDO_ID,
                        principalTable: "PEDIDOS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ITENS_PEDIDO_PRODUTOS_PRODUTO_ID",
                        column: x => x.PRODUTO_ID,
                        principalTable: "PRODUTOS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMENTOS_ESTOQUE_PEDIDO_ID",
                table: "MOVIMENTOS_ESTOQUE",
                column: "PEDIDO_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ITENS_PEDIDO_PEDIDO_ID",
                table: "ITENS_PEDIDO",
                column: "PEDIDO_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ITENS_PEDIDO_PRODUTO_ID",
                table: "ITENS_PEDIDO",
                column: "PRODUTO_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ITENS_PEDIDO_TENANT_ID_PEDIDO_ID",
                table: "ITENS_PEDIDO",
                columns: new[] { "TENANT_ID", "PEDIDO_ID" });

            migrationBuilder.CreateIndex(
                name: "IX_PEDIDOS_CLIENTE_ID",
                table: "PEDIDOS",
                column: "CLIENTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_PEDIDOS_TENANT_ID_DATA_CADASTRO",
                table: "PEDIDOS",
                columns: new[] { "TENANT_ID", "DATA_CADASTRO" });

            migrationBuilder.AddForeignKey(
                name: "FK_MOVIMENTOS_ESTOQUE_PEDIDOS_PEDIDO_ID",
                table: "MOVIMENTOS_ESTOQUE",
                column: "PEDIDO_ID",
                principalTable: "PEDIDOS",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MOVIMENTOS_ESTOQUE_PEDIDOS_PEDIDO_ID",
                table: "MOVIMENTOS_ESTOQUE");

            migrationBuilder.DropTable(
                name: "ITENS_PEDIDO");

            migrationBuilder.DropTable(
                name: "PEDIDOS");

            migrationBuilder.DropIndex(
                name: "IX_MOVIMENTOS_ESTOQUE_PEDIDO_ID",
                table: "MOVIMENTOS_ESTOQUE");
        }
    }
}
