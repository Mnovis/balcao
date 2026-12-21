using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IVinculoRepository
    {
        #region Métodos Abstratos

        /// <summary>
        /// Confere se a pessoa ainda está na empresa com o papel informado (usado a cada chamada com token).
        /// </summary>
        Task<bool> ExisteAsync(Guid usuarioId, Guid empresaId, string perfil);

        /// <summary>
        /// Vínculo da pessoa com a empresa, com o perfil.
        /// </summary>
        Task<Vinculo?> ObterAsync(Guid usuarioId, Guid empresaId);

        /// <summary>
        /// Equipe da empresa: vínculos com usuário e perfil.
        /// </summary>
        Task<List<Vinculo>> ObterDaEmpresaAsync(Guid empresaId);

        Task InserirAsync(Vinculo vinculo);

        Task ExcluirAsync(Vinculo vinculo);

        #endregion
    }
}
