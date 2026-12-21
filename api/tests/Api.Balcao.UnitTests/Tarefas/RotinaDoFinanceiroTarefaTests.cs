using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Tarefas
{
    public class RotinaDoFinanceiroTarefaTests
    {
        [Fact]
        public void EmailDeVencidaTrazValorEDataEProtegeOsNomes()
        {
            var lancamento = new Lancamento
            {
                Descricao = "Plano mensal (12/2026)",
                Valor = 1129.90m,
                Vencimento = new DateOnly(2026, 12, 10),
                Cliente = new Cliente { Nome = "Bruno <i>" }
            };

            var (assunto, html, texto) = RotinaDoFinanceiroTarefa.MontarEmail("Anilha", lancamento);

            assunto.Should().Be("Sua mensalidade na Anilha venceu em 10/12");
            texto.Should().Contain("\"Plano mensal (12/2026)\", de R$ 1.129,90, venceu em 10/12/2026");
            html.Should().Contain("Bruno &lt;i&gt;").And.NotContain("Bruno <i>");
        }
    }
}
