using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IPedidoRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Pedido pedido);
        Task AtualizarAsync(Pedido pedido);
        Task<List<Pedido>> ObterTodosAsync(TipoPedido? tipo, StatusPedido? status);
        Task<Pedido?> ObterPorIdAsync(Guid id);
        Task TravarAsync(Guid id);
        Task<bool> ExisteDoClienteAsync(Guid clienteId);

        #endregion
    }
}
