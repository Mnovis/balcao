using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IEquipeService
    {
        #region Métodos Abstratos

        Task<EquipeResponse> ObterEquipe();

        Task<MembroResponse> RemoverMembro(Guid usuarioId);

        #endregion
    }
}
