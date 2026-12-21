using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IEmpresaRepository
    {
        #region Métodos Abstratos

        Task<bool> ExisteSlugAsync(string slug);

        Task<Empresa?> ObterPorIdAsync(Guid id);

        /// <summary>
        /// Todas as empresas (usado pelas tarefas do worker, que passam por cada uma).
        /// </summary>
        Task<List<Empresa>> ObterTodasAsync();

        #endregion
    }
}
