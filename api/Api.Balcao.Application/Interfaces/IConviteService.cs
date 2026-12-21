using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IConviteService
    {
        #region Métodos Abstratos

        Task<ConviteResponse> Convidar(ConvidarRequest request);

        Task<ConviteResponse> CancelarConvite(Guid id);

        Task<ConvitePublicoResponse> ObterConvite(string token);

        Task<AutenticarUsuarioResponse> AceitarConvite(string token, AceitarConviteRequest request);

        #endregion
    }
}
