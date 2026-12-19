using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IMovimentoEstoqueRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(MovimentoEstoque movimento);
        Task<List<MovimentoEstoque>> ObterPorProdutoAsync(Guid produtoId);
        Task<decimal> ObterSaldoAsync(Guid produtoId);
        Task<Dictionary<Guid, decimal>> ObterSaldosAsync();

        #endregion
    }
}
