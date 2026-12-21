using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Assinaturas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ASSINATURAS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    PLANO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    STATUS = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    STRIPE_CUSTOMER_ID = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    STRIPE_SUBSCRIPTION_ID = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    VALIDA_ATE = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DATA_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ASSINATURAS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ASSINATURAS_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ASSINATURAS_STRIPE_SUBSCRIPTION_ID",
                table: "ASSINATURAS",
                column: "STRIPE_SUBSCRIPTION_ID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ASSINATURAS_TENANT_ID",
                table: "ASSINATURAS",
                column: "TENANT_ID",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ASSINATURAS");
        }
    }
}
