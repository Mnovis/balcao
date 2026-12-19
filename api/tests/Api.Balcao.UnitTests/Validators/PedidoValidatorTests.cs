using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Validators
{
    public class PedidoValidatorTests
    {
        private readonly PedidoValidator _validator = new();

        [Fact]
        public void PedidoSemClienteComItemPassa()
        {
            var pedido = Pedido.Criar(TipoPedido.Pedido, null, null);
            pedido.AdicionarItem(Guid.NewGuid(), 1, 32.90m);

            _validator.Validate(pedido).IsValid.Should().BeTrue();
        }

        [Fact]
        public void PedidoSemItensFalha()
        {
            var pedido = Pedido.Criar(TipoPedido.Pedido, null, null);

            _validator.Validate(pedido).Errors.Should().ContainSingle(e => e.ErrorMessage == "Adicione pelo menos um item.");
        }

        [Fact]
        public void OrcamentoSemClienteFalha()
        {
            var orcamento = Pedido.Criar(TipoPedido.Orcamento, null, null);
            orcamento.AdicionarItem(Guid.NewGuid(), 10, 38.90m);

            _validator.Validate(orcamento).Errors.Should().ContainSingle(e => e.ErrorMessage == "Informe o cliente do orçamento.");
        }

        [Theory]
        [InlineData(0, "A quantidade de cada item deve ser maior que zero.")]
        [InlineData(-1, "A quantidade de cada item deve ser maior que zero.")]
        [InlineData(1.2345, "A quantidade de cada item deve ter no máximo 3 casas decimais.")]
        public void QuantidadeInvalidaFalha(decimal quantidade, string mensagem)
        {
            var pedido = Pedido.Criar(TipoPedido.Pedido, null, null);
            pedido.AdicionarItem(Guid.NewGuid(), quantidade, 10m);

            _validator.Validate(pedido).Errors.Should().ContainSingle(e => e.ErrorMessage == mensagem);
        }
    }
}
