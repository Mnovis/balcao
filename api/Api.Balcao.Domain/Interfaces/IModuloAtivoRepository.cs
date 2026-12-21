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
        Task InserirVariosAsync(IEnumerable<ModuloAtivo> modulos);
        Task<List<Modulo>> ObterLigadosAsync();

        /// <summary>
        /// O módulo vale de verdade: ligado pelo Dono e dentro do limite do plano.
        /// </summary>
        Task<bool> EstaLigadoAsync(Modulo modulo);

        #endregion
    }
}
