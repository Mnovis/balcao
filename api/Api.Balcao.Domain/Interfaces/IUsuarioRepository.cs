using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IUsuarioRepository
    {
        #region Métodos Abstratos

        /// <summary>
        /// Grava o usuário junto com os vínculos (e a empresa nova, se houver) num só SaveChanges.
        /// </summary>
        Task InserirAsync(Usuario usuario);

        /// <summary>
        /// Busca pelo e-mail trazendo os vínculos com empresa e perfil (usado no login).
        /// </summary>
        Task<Usuario?> ObterPorEmailAsync(string email);

        /// <summary>
        /// Busca pelo id trazendo os vínculos com empresa e perfil (usado na troca de empresa).
        /// </summary>
        Task<Usuario?> ObterPorIdAsync(Guid id);

        #endregion
    }
}
