using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IModuloService
    {
        #region Métodos Abstratos

        Task<List<ModuloResponse>> ObterModulos();
        Task<ModuloResponse> AlterarModulo(string nomeModulo, ModuloRequest request);

        #endregion
    }
}
