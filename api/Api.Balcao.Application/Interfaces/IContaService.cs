using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IContaService
    {
        #region Métodos Abstratos

        Task<CriarContaResponse> CriarConta(CriarContaRequest request);

        #endregion
    }
}
