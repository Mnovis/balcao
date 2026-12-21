using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RedefinicoesSenha : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "REDEFINICOES_SENHA",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    USUARIO_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TOKEN_HASH = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EXPIRA_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    USADO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EMAIL_ENVIADO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REDEFINICOES_SENHA", x => x.ID);
                    table.ForeignKey(
                        name: "FK_REDEFINICOES_SENHA_USUARIOS_USUARIO_ID",
                        column: x => x.USUARIO_ID,
                        principalTable: "USUARIOS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_REDEFINICOES_SENHA_TOKEN_HASH",
                table: "REDEFINICOES_SENHA",
                column: "TOKEN_HASH",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_REDEFINICOES_SENHA_USUARIO_ID",
                table: "REDEFINICOES_SENHA",
                column: "USUARIO_ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "REDEFINICOES_SENHA");
        }
    }
}
