using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IModuloAtivoRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(ModuloAtivo moduloAtivo);
        Task AtualizarAsync(ModuloAtivo moduloAtivo);
        Task<List<ModuloAtivo>> ObterTodosAsync();
        Task<ModuloAtivo?> ObterPorModuloAsync(Modulo modulo);
        Task<bool> EstaLigadoAsync(Modulo modulo);

        #endregion
    }
}
