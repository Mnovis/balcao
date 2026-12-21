using Api.Balcao.Domain.Models;

namespace Api.Balcao.Application.Interfaces
{
    public interface IAdminService
    {
        #region Métodos Abstratos

        /// <summary>
        /// Todas as empresas da plataforma, com plano e tamanho (só leitura).
        /// </summary>
        Task<List<EmpresaNaPlataforma>> ListarEmpresas();

        #endregion
    }
}
