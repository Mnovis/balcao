using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Balcao.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Agendamentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AGENDAMENTOS",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    TENANT_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    CLIENTE_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    RECURSO_ID = table.Column<Guid>(type: "uuid", nullable: false),
                    INICIO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FIM = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OBSERVACOES = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    STATUS = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    LEMBRETE_ENVIADO_EM = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DATA_CADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AGENDAMENTOS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_AGENDAMENTOS_CLIENTES_CLIENTE_ID",
                        column: x => x.CLIENTE_ID,
                        principalTable: "CLIENTES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AGENDAMENTOS_EMPRESAS_TENANT_ID",
                        column: x => x.TENANT_ID,
                        principalTable: "EMPRESAS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AGENDAMENTOS_RECURSOS_RECURSO_ID",
                        column: x => x.RECURSO_ID,
                        principalTable: "RECURSOS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AGENDAMENTOS_CLIENTE_ID",
                table: "AGENDAMENTOS",
                column: "CLIENTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_AGENDAMENTOS_RECURSO_ID",
                table: "AGENDAMENTOS",
                column: "RECURSO_ID");

            migrationBuilder.CreateIndex(
                name: "IX_AGENDAMENTOS_TENANT_ID_INICIO",
                table: "AGENDAMENTOS",
                columns: new[] { "TENANT_ID", "INICIO" });

            migrationBuilder.CreateIndex(
                name: "IX_AGENDAMENTOS_TENANT_ID_RECURSO_ID_INICIO",
                table: "AGENDAMENTOS",
                columns: new[] { "TENANT_ID", "RECURSO_ID", "INICIO" });

            //Trava contra horário repetido, no próprio banco: dois horários não cancelados do mesmo
            //recurso não podem se sobrepor. tstzrange(INICIO, FIM) é o intervalo [INICIO, FIM), e
            //&& quer dizer "se sobrepõem". Vale mesmo com duas marcações gravando ao mesmo tempo.
            //O btree_gist deixa o índice GiST comparar o RECURSO_ID com "=" junto com o intervalo.
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.Sql("""
                ALTER TABLE "AGENDAMENTOS" ADD CONSTRAINT "EX_AGENDAMENTOS_SEM_SOBREPOSICAO"
                EXCLUDE USING gist ("RECURSO_ID" WITH =, tstzrange("INICIO", "FIM") WITH &&)
                WHERE ("STATUS" <> 'Cancelado');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AGENDAMENTOS");
        }
    }
}
