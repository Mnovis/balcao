using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Tarefas;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Tarefas
{
    public class ResumoSemanalTarefaTests
    {
        private static readonly ClientesDoPainel Clientes = new(3, 1, []);

        private static PainelResponse Painel(FaturamentoDoPainel? faturamento, AgendaDoPainel? agenda) =>
            new(new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13),
                DateTime.UtcNow, faturamento, new PedidosDoPainel(12, 9, [], []), agenda, Clientes);

        [Fact]
        public void EmailTrazCadaNumeroComASemanaAnterior()
        {
            var painel = Painel(new FaturamentoDoPainel(1234.5m, 980m, []), new AgendaDoPainel(30, 144, 0.2083, 0.25, []));

            var (assunto, html, texto) = ResumoSemanalTarefa.MontarEmail("Anilha <Fit>", painel, 150m);

            assunto.Should().Be("Resumo da semana na Anilha <Fit>: 14/12 a 20/12");
            texto.Should().Contain("- Faturamento: R$ 1.234,50 (semana anterior: R$ 980,00)")
                .And.Contain("- Pedidos entregues: 12 (semana anterior: 9)")
                .And.Contain("- Ocupação da agenda: 21% (semana anterior: 25%)")
                .And.Contain("- Clientes novos: 3 (semana anterior: 1)")
                .And.Contain("- Contas a receber vencidas: R$ 150,00");
            html.Should().Contain("Anilha &lt;Fit&gt;").And.NotContain("<Fit>");
        }

        [Fact]
        public void ModuloDesligadoESemVencidasNaoAparecem()
        {
            var (_, _, texto) = ResumoSemanalTarefa.MontarEmail("Tijolo", Painel(null, null), null);

            texto.Should().NotContain("Faturamento").And.NotContain("Ocupação").And.NotContain("vencidas")
                .And.Contain("Pedidos entregues").And.Contain("Clientes novos");
        }
    }
}
