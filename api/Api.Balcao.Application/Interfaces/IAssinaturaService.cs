using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IAssinaturaService
    {
        #region Métodos Abstratos

        Task<AssinaturaResponse> ObterAssinatura();

        #endregion
    }
}
