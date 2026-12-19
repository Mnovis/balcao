using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IClienteService
    {
        #region Métodos Abstratos

        Task<ClienteResponse> CriarCliente(ClienteRequest request);
        Task<ClienteResponse> AtualizarCliente(Guid id, ClienteRequest request);
        Task<ClienteResponse> ExcluirCliente(Guid id);
        Task<ClienteResponse> ObterClientePorId(Guid id);
        Task<List<ClienteResponse>> ObterTodosClientes();

        #endregion
    }
}
