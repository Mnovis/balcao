using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class MensalidadeTests
    {
        [Fact]
        public void LancamentoDoMesLevaValorClienteEMes()
        {
            var mensalidade = new Mensalidade { ClienteId = Guid.NewGuid(), Descricao = "Plano mensal", Valor = 129.90m, DiaVencimento = 10 };

            var vencimento = mensalidade.VencimentoNoMesDe(new DateOnly(2027, 2, 25));
            vencimento.Should().Be(new DateOnly(2027, 2, 10));

            var lancamento = mensalidade.GerarLancamento(vencimento);
            lancamento.Tipo.Should().Be(TipoLancamento.Receita);
            lancamento.Descricao.Should().Be("Plano mensal (02/2027)");
            lancamento.Valor.Should().Be(129.90m);
            lancamento.ClienteId.Should().Be(mensalidade.ClienteId);
            lancamento.MensalidadeId.Should().Be(mensalidade.Id);
            lancamento.Pago.Should().BeFalse();
        }
    }
}
