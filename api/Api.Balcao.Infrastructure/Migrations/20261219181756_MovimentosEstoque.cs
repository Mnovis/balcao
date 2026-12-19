using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MovimentosEstoque : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MOVIMENTOS_ESTOQUE",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    PRODUTO_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TIPO = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    QUANTIDADE = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    MOTIVO = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PEDIDO_ID = table.Column<Guid>(type: "uuid", nullable: true),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MOVIMENTOS_ESTOQUE", x => x.ID);
                    table.ForeignKey(
                        name: "FK_MOVIMENTOS_ESTOQUE_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MOVIMENTOS_ESTOQUE_PRODUTOS_PRODUTO_ID",
                        column: x => x.PRODUTO_ID,
                        principalTable: "PRODUTOS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMENTOS_ESTOQUE_PRODUTO_ID",
                table: "MOVIMENTOS_ESTOQUE",
                column: "PRODUTO_ID");

            migrationBuilder.CreateIndex(
                name: "IX_MOVIMENTOS_ESTOQUE_TENANT_ID_PRODUTO_ID_DATA_CADASTRO",
                table: "MOVIMENTOS_ESTOQUE",
                columns: new[] { "TENANT_ID", "PRODUTO_ID", "DATA_CADASTRO" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MOVIMENTOS_ESTOQUE");
        }
    }
}
