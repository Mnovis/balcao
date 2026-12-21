using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IRedefinicaoSenhaRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(RedefinicaoSenha redefinicao);

        Task AtualizarAsync(RedefinicaoSenha redefinicao);

        /// <summary>
        /// Busca pelo hash do token, com o usuário.
        /// </summary>
        Task<RedefinicaoSenha?> ObterPorTokenHashAsync(string tokenHash);

        /// <summary>
        /// Trava a linha até o fim da transação: o mesmo link usado duas vezes ao mesmo tempo vale uma.
        /// </summary>
        Task TravarPorTokenHashAsync(string tokenHash);

        /// <summary>
        /// Links ainda válidos do usuário (todos param de valer quando um é usado).
        /// </summary>
        Task<List<RedefinicaoSenha>> ObterPendentesDoUsuarioAsync(Guid usuarioId);

        /// <summary>
        /// Pedido com o usuário, para o worker montar o e-mail.
        /// </summary>
        Task<RedefinicaoSenha?> ObterParaEnvioAsync(Guid id);

        #endregion
    }
}
