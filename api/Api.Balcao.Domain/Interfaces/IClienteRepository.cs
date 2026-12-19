using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IClienteRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Cliente cliente);
        Task AtualizarAsync(Cliente cliente);
        Task ExcluirAsync(Cliente cliente);
        Task<List<Cliente>> ObterTodosAsync();
        Task<Cliente?> ObterPorIdAsync(Guid id);
        Task<List<Cliente>> ObterPorIdsAsync(IEnumerable<Guid> ids);

        #endregion
    }
}
