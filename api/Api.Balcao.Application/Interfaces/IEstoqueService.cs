using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IEstoqueService
    {
        #region Métodos Abstratos

        Task<MovimentoResponse> LancarMovimento(Guid produtoId, MovimentoRequest request);
        Task<List<MovimentoResponse>> ObterMovimentos(Guid produtoId);

        #endregion
    }
}
