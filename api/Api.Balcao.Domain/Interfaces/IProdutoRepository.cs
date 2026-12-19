using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IProdutoRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Produto produto);
        Task AtualizarAsync(Produto produto);
        Task<List<Produto>> ObterTodosAsync();
        Task<Produto?> ObterPorIdAsync(Guid id);
        Task<bool> ExisteSkuAsync(string sku, Guid idIgnorado);
        Task TravarAsync(Guid id);
        Task<List<Produto>> ObterPorIdsAsync(IEnumerable<Guid> ids);

        #endregion
    }
}
