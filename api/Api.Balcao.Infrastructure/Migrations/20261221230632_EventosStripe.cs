using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventosStripe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EVENTOS_STRIPE",
                columns: table => new
                {
                    ID = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TIPO = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RECEBIDO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EVENTOS_STRIPE", x => x.ID);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EVENTOS_STRIPE");
        }
    }
}
