using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IPerfilRepository
    {
        #region Métodos Abstratos

        Task<Perfil?> ObterPorNomeAsync(string nome);

        #endregion
    }
}
