using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class MovimentoEstoqueTests
    {
        private readonly MovimentoEstoqueValidator _validator = new();

        [Theory]
        [InlineData(TipoMovimento.Entrada, 10, 10)]
        [InlineData(TipoMovimento.Saida, 3, -3)]
        [InlineData(TipoMovimento.Ajuste, -2, -2)]
        [InlineData(TipoMovimento.Ajuste, 4, 4)]
        public void QuantidadeGanhaOSinalDoTipo(TipoMovimento tipo, decimal informada, decimal gravada)
        {
            MovimentoEstoque.Criar(Guid.NewGuid(), tipo, informada, null).Quantidade.Should().Be(gravada);
        }

        [Fact]
        public void SaidaMaiorQueOSaldoERecusada()
        {
            var saida = MovimentoEstoque.Criar(Guid.NewGuid(), TipoMovimento.Saida, 5.5m, null);

            var acao = () => saida.GarantirSaldoSuficiente(5);

            acao.Should().Throw<ConflitoException>()
                .WithMessage("Estoque insuficiente: o saldo é 5 e o movimento tira 5,5.");
        }

        [Fact]
        public void AjusteQueDeixaSaldoNegativoERecusado()
        {
            var ajuste = MovimentoEstoque.Criar(Guid.NewGuid(), TipoMovimento.Ajuste, -1, "Contagem");

            var acao = () => ajuste.GarantirSaldoSuficiente(0);

            acao.Should().Throw<ConflitoException>();
        }

        [Fact]
        public void SaidaDeTodoOSaldoPassa()
        {
            var saida = MovimentoEstoque.Criar(Guid.NewGuid(), TipoMovimento.Saida, 5, null);

            var acao = () => saida.GarantirSaldoSuficiente(5);

            acao.Should().NotThrow();
        }

        [Theory]
        [InlineData(TipoMovimento.Entrada, 0, "A quantidade deve ser maior que zero.")]
        [InlineData(TipoMovimento.Saida, -2, "A quantidade deve ser maior que zero.")]
        [InlineData(TipoMovimento.Ajuste, 0, "A quantidade do ajuste não pode ser zero.")]
        [InlineData(TipoMovimento.Entrada, 1.2345, "A quantidade deve ter no máximo 3 casas decimais.")]
        public void QuantidadeInvalidaFalha(TipoMovimento tipo, decimal quantidade, string mensagem)
        {
            var movimento = MovimentoEstoque.Criar(Guid.NewGuid(), tipo, quantidade, null);

            _validator.Validate(movimento).Errors.Should().ContainSingle(e => e.ErrorMessage == mensagem);
        }

        [Fact]
        public void TipoDesconhecidoFalha()
        {
            var movimento = MovimentoEstoque.Criar(Guid.NewGuid(), 0, 1, null);

            _validator.Validate(movimento).Errors.Should()
                .Contain(e => e.ErrorMessage == "Informe o tipo do movimento: Entrada, Saida ou Ajuste.");
        }
    }
}
