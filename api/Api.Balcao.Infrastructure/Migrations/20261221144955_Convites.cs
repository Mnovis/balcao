using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Convites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CONVITES",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    EMAIL = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PERFIL_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TOKEN_HASH = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CONVIDADO_POR_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EXPIRA_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ACEITO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CANCELADO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EMAIL_ENVIADO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONVITES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_CONVITES_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CONVITES_PERFIS_PERFIL_ID",
                        column: x => x.PERFIL_ID,
                        principalTable: "PERFIS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CONVITES_USUARIOS_CONVIDADO_POR_ID",
                        column: x => x.CONVIDADO_POR_ID,
                        principalTable: "USUARIOS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CONVITES_CONVIDADO_POR_ID",
                table: "CONVITES",
                column: "CONVIDADO_POR_ID");

            migrationBuilder.CreateIndex(
                name: "IX_CONVITES_PERFIL_ID",
                table: "CONVITES",
                column: "PERFIL_ID");

            migrationBuilder.CreateIndex(
                name: "IX_CONVITES_TENANT_ID_EMAIL",
                table: "CONVITES",
                columns: new[] { "TENANT_ID", "EMAIL" });

            migrationBuilder.CreateIndex(
                name: "IX_CONVITES_TOKEN_HASH",
                table: "CONVITES",
                column: "TOKEN_HASH",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CONVITES");
        }
    }
}
