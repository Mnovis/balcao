namespace Api.Balcao.Domain.Interfaces
{
    public interface IVinculoRepository
    {
        #region Métodos Abstratos

        /// <summary>
        /// Confere se a pessoa ainda está na empresa com o papel informado (usado a cada chamada com token).
        /// </summary>
        Task<bool> ExisteAsync(Guid usuarioId, Guid empresaId, string perfil);

        #endregion
    }
}
