using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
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
    }
}
