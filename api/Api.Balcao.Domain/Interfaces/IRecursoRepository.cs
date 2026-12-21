using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IRecursoRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Recurso recurso);
        Task AtualizarAsync(Recurso recurso);
        Task<List<Recurso>> ObterTodosAsync();
        Task<Recurso?> ObterPorIdAsync(Guid id);
        Task<bool> ExisteNomeAsync(string nome, Guid idIgnorado);

        #endregion
    }
}
