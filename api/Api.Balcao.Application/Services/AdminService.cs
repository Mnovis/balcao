using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Models;

namespace Api.Balcao.Application.Services
{
    public class AdminService(IEmpresaRepository empresaRepository) : IAdminService
    {
        public Task<List<EmpresaNaPlataforma>> ListarEmpresas() => empresaRepository.ListarNaPlataformaAsync();
    }
}
