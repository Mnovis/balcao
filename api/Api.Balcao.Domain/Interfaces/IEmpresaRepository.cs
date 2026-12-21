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

        /// <summary>
        /// Todas as empresas com plano e tamanho, para o administrador da plataforma (passa por cima do filtro por empresa).
        /// </summary>
        Task<List<Models.EmpresaNaPlataforma>> ListarNaPlataformaAsync();

        #endregion
    }
}
