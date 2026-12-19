using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EMPRESAS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    SLUG = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    SEGMENTO = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EMPRESAS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "PERFIS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PERFIS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "USUARIOS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    EMAIL = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    SENHA = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ADMINISTRADOR_PLATAFORMA = table.Column<bool>(type: "boolean", nullable: false),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USUARIOS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "CLIENTES",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TELEFONE = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    EMAIL = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    OBSERVACOES = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CLIENTES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_CLIENTES_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VINCULOS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    USUARIO_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    EMPRESA_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    PERFIL_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VINCULOS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_VINCULOS_EMPRESAS_EMPRESA_ID",
                        column: x => x.EMPRESA_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VINCULOS_PERFIS_PERFIL_ID",
                        column: x => x.PERFIL_ID,
                        principalTable: "PERFIS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VINCULOS_USUARIOS_USUARIO_ID",
                        column: x => x.USUARIO_ID,
                        principalTable: "USUARIOS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "PERFIS",
                columns: new[] { "ID", "NOME" },
                values: new object[,]
                {
                    { new Guid("8b2f6a3e-1c4d-4e5f-9a10-000000000001"), "Dono" },
                    { new Guid("8b2f6a3e-1c4d-4e5f-9a10-000000000002"), "Gerente" },
                    { new Guid("8b2f6a3e-1c4d-4e5f-9a10-000000000003"), "Atendente" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CLIENTES_TENANT_ID_NOME",
                table: "CLIENTES",
                columns: new[] { "TENANT_ID", "NOME" });

            migrationBuilder.CreateIndex(
                name: "IX_EMPRESAS_SLUG",
                table: "EMPRESAS",
                column: "SLUG",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PERFIS_NOME",
                table: "PERFIS",
                column: "NOME",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_USUARIOS_EMAIL",
                table: "USUARIOS",
                column: "EMAIL",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VINCULOS_EMPRESA_ID",
                table: "VINCULOS",
                column: "EMPRESA_ID");

            migrationBuilder.CreateIndex(
                name: "IX_VINCULOS_PERFIL_ID",
                table: "VINCULOS",
                column: "PERFIL_ID");

            migrationBuilder.CreateIndex(
                name: "IX_VINCULOS_USUARIO_ID_EMPRESA_ID",
                table: "VINCULOS",
                columns: new[] { "USUARIO_ID", "EMPRESA_ID" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CLIENTES");

            migrationBuilder.DropTable(
                name: "VINCULOS");

            migrationBuilder.DropTable(
                name: "EMPRESAS");

            migrationBuilder.DropTable(
                name: "PERFIS");

            migrationBuilder.DropTable(
                name: "USUARIOS");
        }
    }
}
