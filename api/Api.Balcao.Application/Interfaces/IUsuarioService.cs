using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IUsuarioService
    {
        #region Métodos Abstratos

        Task<AutenticarUsuarioResponse> AutenticarUsuario(AutenticarUsuarioRequest request);

        Task<AutenticarUsuarioResponse> TrocarEmpresa(TrocarEmpresaRequest request);

        /// <summary>
        /// Gera o acesso (token) da pessoa numa empresa dela. Usado depois do aceite do convite.
        /// </summary>
        Task<AutenticarUsuarioResponse> EntrarNaEmpresa(Guid usuarioId, Guid empresaId);

        #endregion
    }
}
