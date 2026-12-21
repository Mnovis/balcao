using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Tarefas
{
    public class EnviarConviteTarefaTests
    {
        private static Convite Convite(string empresa, string quem) => new()
        {
            Empresa = new Empresa { Nome = empresa },
            Perfil = new Perfil { Nome = Perfil.Atendente },
            ConvidadoPor = new Usuario { Nome = quem }
        };

        [Fact]
        public void EmailTrazEmpresaPapelELink()
        {
            var (assunto, html, texto) = EnviarConviteTarefa.MontarEmail(
                Convite("Tijolo", "Rafael Tijolo"), "http://localhost:3000/convite/abc123");

            assunto.Should().Be("Rafael Tijolo convidou você para a equipe da Tijolo no Balcão");
            texto.Should().Contain("Tijolo").And.Contain("Atendente").And.Contain("http://localhost:3000/convite/abc123")
                .And.Contain("7 dias");
            html.Should().Contain("href=\"http://localhost:3000/convite/abc123\"");
        }

        [Fact]
        public void NomeComHtmlViraTextoNoEmail()
        {
            var (_, html, _) = EnviarConviteTarefa.MontarEmail(
                Convite("<script>alert(1)</script>", "Ana"), "http://localhost:3000/convite/abc");

            html.Should().NotContain("<script>").And.Contain("&lt;script&gt;");
        }
    }
}
