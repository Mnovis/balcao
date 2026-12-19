using Api.Balcao.Application.DTOs;
using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Application.Interfaces
{
    public interface IPedidoService
    {
        #region Métodos Abstratos

        Task<PedidoResponse> CriarPedido(PedidoRequest request);
        Task<PedidoResponse> AvancarPedido(Guid id);
        Task<PedidoResponse> CancelarPedido(Guid id);
        Task<PedidoResponse> ConverterOrcamento(Guid id);
        Task<PedidoResponse> ObterPedidoPorId(Guid id);
        Task<List<PedidoResponse>> ObterTodosPedidos(TipoPedido? tipo, StatusPedido? status);

        #endregion
    }
}
