using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AvisoDeMensalidadeVencida : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AVISO_VENCIDO_ENVIADO_EM",
                table: "LANCAMENTOS",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AVISO_VENCIDO_ENVIADO_EM",
                table: "LANCAMENTOS");
        }
    }
}
