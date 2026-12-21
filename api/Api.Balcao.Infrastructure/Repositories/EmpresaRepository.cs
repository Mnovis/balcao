using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Models;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    public class EmpresaRepository(DataContext dataContext) : IEmpresaRepository
    {
        public async Task<bool> ExisteSlugAsync(string slug)
        {
            return await dataContext.Set<Empresa>().AnyAsync(e => e.Slug == slug);
        }

        public async Task<Empresa?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Empresa>().FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<List<Empresa>> ObterTodasAsync()
        {
            return await dataContext.Set<Empresa>().AsNoTracking().OrderBy(e => e.Nome).ToListAsync();
        }

        public async Task<List<EmpresaNaPlataforma>> ListarNaPlataformaAsync()
        {
            //Sem empresa no token, o filtro global não deixaria ver nada: aqui ele é ignorado de propósito
            var assinaturas = dataContext.Set<Assinatura>().IgnoreQueryFilters();
            var modulos = dataContext.Set<ModuloAtivo>().IgnoreQueryFilters();

            var empresas = await dataContext.Set<Empresa>().AsNoTracking()
                .OrderBy(e => e.Nome)
                .Select(e => new
                {
                    e.Id, e.Nome, e.Segmento, e.DataCadastro,
                    Assinatura = assinaturas.FirstOrDefault(a => a.TenantId == e.Id),
                    Pessoas = e.Vinculos!.Count,
                    //"sem linha = ligado" vale para contas antigas: conta as linhas desligadas e desconta de 5
                    Desligados = modulos.Count(m => m.TenantId == e.Id && !m.Ativo)
                })
                .ToListAsync();

            var agora = DateTime.UtcNow;
            var totalDeModulos = Enum.GetValues<Domain.Enums.Modulo>().Length;

            return empresas.Select(e => new EmpresaNaPlataforma(
                e.Id, e.Nome, e.Segmento, e.DataCadastro,
                e.Assinatura?.ProValeEm(agora) == true ? "Pro" : "Gratis",
                e.Assinatura?.Status.ToString(),
                e.Assinatura?.ValidaAte,
                e.Pessoas,
                totalDeModulos - e.Desligados)).ToList();
        }
    }
}
