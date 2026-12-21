using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IConviteRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Convite convite);

        Task AtualizarAsync(Convite convite);

        /// <summary>
        /// Convite da empresa logada (filtro global).
        /// </summary>
        Task<Convite?> ObterPorIdAsync(Guid id);

        /// <summary>
        /// Convites ainda válidos da empresa logada; com email, só os daquele email.
        /// </summary>
        Task<List<Convite>> ObterPendentesAsync(string? email = null);

        /// <summary>
        /// Busca pelo hash do token, de qualquer empresa: quem abre o link ainda não tem login.
        /// </summary>
        Task<Convite?> ObterPorTokenHashAsync(string tokenHash);

        /// <summary>
        /// Trava a linha do convite até o fim da transação: dois aceites ao mesmo tempo viram um.
        /// </summary>
        Task TravarPorTokenHashAsync(string tokenHash);

        /// <summary>
        /// Convite com empresa, papel e quem convidou, para o worker montar o e-mail (sem login).
        /// </summary>
        Task<Convite?> ObterParaEnvioAsync(Guid id);

        #endregion
    }
}
