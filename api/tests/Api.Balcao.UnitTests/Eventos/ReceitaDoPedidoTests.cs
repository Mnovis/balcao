using Api.Balcao.Application.Eventos;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Eventos;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Models;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Eventos
{
    public class ReceitaDoPedidoTests
    {
        [Fact]
        public async Task OMesmoEventoDuasVezesViraUmaReceitaSo()
        {
            var lancamentos = new LancamentosEmMemoria();
            var reacao = new ReceitaDoPedido(lancamentos, new ModulosLigados());
            var evento = new PedidoEntregue(Guid.NewGuid(), null, 45.50m, new DateTime(2026, 12, 21, 15, 30, 0, DateTimeKind.Utc));

            await reacao.ReagirAsync(evento);
            await reacao.ReagirAsync(evento);

            var receita = lancamentos.Gravados.Should().ContainSingle().Subject;
            receita.Valor.Should().Be(45.50m);
            receita.Pago.Should().BeTrue();
            receita.Descricao.Should().Be("Pedido de 21/12 às 12:30"); //15:30 UTC é 12:30 em Brasília
        }

        private class LancamentosEmMemoria : ILancamentoRepository
        {
            public List<Lancamento> Gravados { get; } = new();

            public Task InserirAsync(Lancamento lancamento) { Gravados.Add(lancamento); return Task.CompletedTask; }
            public Task<bool> ExisteDoPedidoAsync(Guid pedidoId) => Task.FromResult(Gravados.Any(l => l.PedidoId == pedidoId));

            public Task AtualizarAsync(Lancamento lancamento) => throw new NotImplementedException();
            public Task ExcluirAsync(Lancamento lancamento) => throw new NotImplementedException();
            public Task<Lancamento?> ObterPorIdAsync(Guid id) => throw new NotImplementedException();
            public Task<List<Lancamento>> ObterDoPeriodoAsync(DateOnly de, DateOnly ate) => throw new NotImplementedException();
            public Task<ResumoDoMes> ObterResumoAsync(DateOnly de, DateOnly ate, DateOnly hoje) => throw new NotImplementedException();
            public Task<bool> ExisteDoClienteAsync(Guid clienteId) => throw new NotImplementedException();
            public Task<bool> ExisteDaMensalidadeNoMesAsync(Guid mensalidadeId, DateOnly vencimento) => throw new NotImplementedException();
            public Task<List<Lancamento>> ObterMensalidadesVencidasSemAvisoAsync(DateOnly hoje) => throw new NotImplementedException();
        }

        private class ModulosLigados : IModuloAtivoRepository
        {
            public Task<bool> EstaLigadoAsync(Modulo modulo) => Task.FromResult(true);

            public Task InserirAsync(ModuloAtivo moduloAtivo) => throw new NotImplementedException();
            public Task AtualizarAsync(ModuloAtivo moduloAtivo) => throw new NotImplementedException();
            public Task<List<ModuloAtivo>> ObterTodosAsync() => throw new NotImplementedException();
            public Task<ModuloAtivo?> ObterPorModuloAsync(Modulo modulo) => throw new NotImplementedException();
            public Task InserirVariosAsync(IEnumerable<ModuloAtivo> modulos) => throw new NotImplementedException();
            public Task<List<Modulo>> ObterLigadosAsync() => throw new NotImplementedException();
        }
    }
}
