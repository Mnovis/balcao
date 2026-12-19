using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class PedidoTests
    {
        private static readonly Guid Carne = Guid.NewGuid();
        private static readonly Guid Pao = Guid.NewGuid();

        private static Pedido PedidoCom(StatusPedido status)
        {
            var pedido = Pedido.Criar(TipoPedido.Pedido, null, null);
            pedido.AdicionarItem(Pao, 1, 3.50m);
            pedido.Status = status;
            return pedido;
        }

        private static Pedido Orcamento()
        {
            var orcamento = Pedido.Criar(TipoPedido.Orcamento, Guid.NewGuid(), "Reforma da cozinha");
            orcamento.AdicionarItem(Pao, 10, 38.90m);
            return orcamento;
        }

        #region Criação e total

        [Fact]
        public void PedidoNasceRecebidoEOrcamentoNasceAberto()
        {
            Pedido.Criar(TipoPedido.Pedido, null, null).Status.Should().Be(StatusPedido.Recebido);
            Pedido.Criar(TipoPedido.Orcamento, Guid.NewGuid(), null).Status.Should().Be(StatusPedido.Aberto);
        }

        [Fact]
        public void TotalSomaOsItensComOPrecoDoDia()
        {
            var pedido = Pedido.Criar(TipoPedido.Pedido, null, null);
            pedido.AdicionarItem(Carne, 1.5m, 39.90m); //59,85
            pedido.AdicionarItem(Pao, 2, 3.50m); //7,00

            pedido.Total.Should().Be(66.85m);
        }

        [Fact]
        public void TotalDoItemArredondaOsCentavos()
        {
            var pedido = Pedido.Criar(TipoPedido.Pedido, null, null);
            pedido.AdicionarItem(Carne, 0.333m, 10m); //3,33
            pedido.AdicionarItem(Pao, 0.125m, 10.20m); //1,275 vira 1,28

            pedido.Itens.Select(i => i.Total).Should().Equal(3.33m, 1.28m);
            pedido.Total.Should().Be(4.61m);
        }

        [Fact]
        public void MesmoProdutoDuasVezesViraUmItemSo()
        {
            var pedido = Pedido.Criar(TipoPedido.Pedido, null, null);
            pedido.AdicionarItem(Pao, 2, 3.50m);
            pedido.AdicionarItem(Pao, 3, 3.50m);

            pedido.Itens.Should().ContainSingle().Which.Quantidade.Should().Be(5);
        }

        [Fact]
        public void NaoIncluiItemEmPedidoQueJaAndou()
        {
            var pedido = PedidoCom(StatusPedido.EmPreparo);

            var acao = () => pedido.AdicionarItem(Carne, 1, 39.90m);

            acao.Should().Throw<ConflitoException>().WithMessage("Não é possível incluir itens em um pedido em preparo.");
        }

        #endregion

        #region Avançar

        [Fact]
        public void PedidoAvancaAteEntregue()
        {
            var pedido = PedidoCom(StatusPedido.Recebido);
            var caminho = new List<StatusPedido>();

            for (var i = 0; i < 3; i++)
            {
                pedido.Avancar();
                caminho.Add(pedido.Status);
            }

            caminho.Should().Equal(StatusPedido.EmPreparo, StatusPedido.Pronto, StatusPedido.Entregue);
        }

        [Theory]
        [InlineData(StatusPedido.Entregue, "Não é possível avançar um pedido entregue.")]
        [InlineData(StatusPedido.Cancelado, "Não é possível avançar um pedido cancelado.")]
        public void PedidoNoFimNaoAvanca(StatusPedido status, string mensagem)
        {
            var acao = () => PedidoCom(status).Avancar();

            acao.Should().Throw<ConflitoException>().WithMessage(mensagem);
        }

        [Fact]
        public void OrcamentoNaoAvanca()
        {
            var acao = () => Orcamento().Avancar();

            acao.Should().Throw<ConflitoException>().WithMessage("Orçamento não avança de status: transforme em pedido primeiro.");
        }

        #endregion

        #region Cancelar

        [Theory]
        [InlineData(StatusPedido.Recebido)]
        [InlineData(StatusPedido.EmPreparo)]
        [InlineData(StatusPedido.Pronto)]
        public void PedidoCancelaAntesDaEntrega(StatusPedido status)
        {
            var pedido = PedidoCom(status);

            pedido.Cancelar();

            pedido.Status.Should().Be(StatusPedido.Cancelado);
        }

        [Fact]
        public void OrcamentoAbertoPodeSerCancelado()
        {
            var orcamento = Orcamento();

            orcamento.Cancelar();

            orcamento.Status.Should().Be(StatusPedido.Cancelado);
        }

        [Theory]
        [InlineData(StatusPedido.Entregue, "Não é possível cancelar um pedido entregue.")]
        [InlineData(StatusPedido.Cancelado, "Não é possível cancelar um pedido cancelado.")]
        public void PedidoEntregueOuCanceladoNaoCancela(StatusPedido status, string mensagem)
        {
            var acao = () => PedidoCom(status).Cancelar();

            acao.Should().Throw<ConflitoException>().WithMessage(mensagem);
        }

        #endregion

        #region Converter orçamento

        [Fact]
        public void OrcamentoAbertoViraPedidoRecebido()
        {
            var orcamento = Orcamento();

            orcamento.ConverterEmPedido();

            orcamento.Tipo.Should().Be(TipoPedido.Pedido);
            orcamento.Status.Should().Be(StatusPedido.Recebido);
            orcamento.Total.Should().Be(389m);
        }

        [Fact]
        public void PedidoNaoViraPedidoDeNovo()
        {
            var acao = () => PedidoCom(StatusPedido.Recebido).ConverterEmPedido();

            acao.Should().Throw<ConflitoException>().WithMessage("Só um orçamento aberto pode virar pedido.");
        }

        [Fact]
        public void OrcamentoCanceladoNaoViraPedido()
        {
            var orcamento = Orcamento();
            orcamento.Cancelar();

            var acao = () => orcamento.ConverterEmPedido();

            acao.Should().Throw<ConflitoException>();
        }

        #endregion
    }
}
