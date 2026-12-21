using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class LancamentoTests
    {
        private static readonly DateOnly Hoje = new(2026, 12, 21);

        [Fact]
        public void VencidoEhNaoPagoComVencimentoAntesDeHoje()
        {
            new Lancamento { Vencimento = Hoje.AddDays(-1) }.VencidoEm(Hoje).Should().BeTrue();
            new Lancamento { Vencimento = Hoje }.VencidoEm(Hoje).Should().BeFalse(); //vence hoje: ainda no prazo
            new Lancamento { Vencimento = Hoje.AddDays(-1), PagoEm = DateTime.UtcNow }.VencidoEm(Hoje).Should().BeFalse();
        }

        [Fact]
        public void PagoNaoMudaMais()
        {
            var lancamento = new Lancamento { Vencimento = Hoje };
            lancamento.Pagar(DateTime.UtcNow);

            lancamento.Invoking(l => l.Pagar(DateTime.UtcNow)).Should().Throw<ConflitoException>()
                .WithMessage("Não é possível dar baixa em um lançamento já pago.");
            lancamento.Invoking(l => l.GarantirEmAberto("excluir")).Should().Throw<ConflitoException>();
        }

        [Fact]
        public void ValorPrecisaSerPositivoEComCentavos()
        {
            string[] Erros(decimal valor) => new LancamentoValidator()
                .Validate(new Lancamento { Tipo = Domain.Enums.TipoLancamento.Receita, Descricao = "Venda", Categoria = "Venda", Valor = valor, Vencimento = Hoje })
                .Errors.Select(e => e.ErrorMessage).ToArray();

            Erros(10.50m).Should().BeEmpty();
            Erros(0).Should().Contain("O valor precisa ser maior que zero.");
            Erros(10.555m).Should().ContainSingle().Which.Should().Contain("2 casas decimais");
        }
    }
}
