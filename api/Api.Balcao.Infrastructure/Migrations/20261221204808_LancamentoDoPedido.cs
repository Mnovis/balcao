using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LancamentoDoPedido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PEDIDO_ID",
                table: "LANCAMENTOS",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LANCAMENTOS_PEDIDO_ID",
                table: "LANCAMENTOS",
                column: "PEDIDO_ID",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_LANCAMENTOS_PEDIDOS_PEDIDO_ID",
                table: "LANCAMENTOS",
                column: "PEDIDO_ID",
                principalTable: "PEDIDOS",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LANCAMENTOS_PEDIDOS_PEDIDO_ID",
                table: "LANCAMENTOS");

            migrationBuilder.DropIndex(
                name: "IX_LANCAMENTOS_PEDIDO_ID",
                table: "LANCAMENTOS");

            migrationBuilder.DropColumn(
                name: "PEDIDO_ID",
                table: "LANCAMENTOS");
        }
    }
}
