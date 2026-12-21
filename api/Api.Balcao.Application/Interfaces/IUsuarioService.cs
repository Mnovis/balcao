using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IUsuarioService
    {
        #region Métodos Abstratos

        Task<AutenticarUsuarioResponse> AutenticarUsuario(AutenticarUsuarioRequest request);

        Task<AutenticarUsuarioResponse> TrocarEmpresa(TrocarEmpresaRequest request);

        #endregion
    }
}
