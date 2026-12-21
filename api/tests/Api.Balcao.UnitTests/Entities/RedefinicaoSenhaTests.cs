using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class RedefinicaoSenhaTests
    {
        private static readonly DateTime Agora = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void LinkValeUmaVezSoEPorUmaHora()
        {
            var redefinicao = new RedefinicaoSenha { DataCadastro = Agora, ExpiraEm = Agora.AddHours(RedefinicaoSenha.HorasDeValidade) };

            redefinicao.Pendente(Agora.AddMinutes(59)).Should().BeTrue();
            redefinicao.Pendente(Agora.AddHours(1)).Should().BeFalse();

            redefinicao.Usar(Agora.AddMinutes(10));
            redefinicao.Invoking(r => r.Usar(Agora.AddMinutes(11)))
                .Should().Throw<ApplicationException>().WithMessage(RedefinicaoSenha.Invalido);
        }

        [Fact]
        public void EmailTrazONomeEOLink()
        {
            var (assunto, html, texto) = EnviarRedefinicaoSenhaTarefa.MontarEmail("Rafael <b>", "http://localhost:3000/redefinir-senha/abc");

            assunto.Should().Be("Sua senha nova no Balcão");
            texto.Should().Contain("http://localhost:3000/redefinir-senha/abc").And.Contain("1 hora");
            html.Should().Contain("Rafael &lt;b&gt;").And.NotContain("<b>");
        }
    }
}
