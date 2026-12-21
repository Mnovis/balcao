using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Eventos;
using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Application.Eventos
{
    /// <summary>
    /// Pedido entregue vira receita já paga no Financeiro, com o total do pedido.
    /// Entregue é final (não cancela mais), então a receita nunca fica sobrando.
    /// </summary>
    public class ReceitaDoPedido(
        ILancamentoRepository lancamentoRepository,
        IModuloAtivoRepository moduloAtivoRepository) : IReagirA<PedidoEntregue>
    {
        public async Task ReagirAsync(PedidoEntregue evento)
        {
            if (!await moduloAtivoRepository.EstaLigadoAsync(Modulo.Financeiro)) return;

            //O mesmo evento duas vezes não vira duas receitas (o índice único em PEDIDO_ID também garante)
            if (await lancamentoRepository.ExisteDoPedidoAsync(evento.PedidoId)) return;

            var feitoEm = HorarioDeBrasilia.Converter(evento.PedidoFeitoEm);

            await lancamentoRepository.InserirAsync(new Lancamento
            {
                Tipo = TipoLancamento.Receita,
                Descricao = $"Pedido de {feitoEm:dd/MM} às {feitoEm:HH:mm}",
                Categoria = "Venda",
                Valor = evento.Total,
                Vencimento = HorarioDeBrasilia.Hoje(),
                PagoEm = DateTime.UtcNow,
                ClienteId = evento.ClienteId,
                PedidoId = evento.PedidoId
            });
        }
    }
}
