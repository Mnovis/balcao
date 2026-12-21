using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IMensalidadeRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Mensalidade mensalidade);
        Task AtualizarAsync(Mensalidade mensalidade);
        Task<Mensalidade?> ObterPorIdAsync(Guid id);
        Task<List<Mensalidade>> ObterTodasAsync();
        Task<List<Mensalidade>> ObterAtivasAsync();

        #endregion
    }
}
