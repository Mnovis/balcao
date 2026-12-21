using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Tarefas;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Tarefas
{
    public class AvisoEstoqueBaixoTarefaTests
    {
        private static ProdutoResponse Produto(string nome, decimal saldo, decimal minimo, string unidade = "saco") =>
            new(Guid.NewGuid(), nome, null, 10m, null, unidade, minimo, true, true, DateTime.UtcNow, saldo, saldo <= minimo);

        [Fact]
        public void EmailListaCadaProdutoComSaldoEMinimo()
        {
            var (assunto, html, texto) = AvisoEstoqueBaixoTarefa.MontarEmail("Prumo",
                [Produto("Cimento CP-II", 2.5m, 10), Produto("Areia <fina>", 0, 3, "m³")]);

            assunto.Should().Be("Estoque baixo na Prumo: 2 produtos");
            texto.Should().Contain("- Cimento CP-II: saldo 2,5 saco (mínimo 10)").And.Contain("- Areia <fina>: saldo 0 m³ (mínimo 3)");
            html.Should().Contain("Areia &lt;fina&gt;").And.NotContain("<fina>");
        }
    }
}
