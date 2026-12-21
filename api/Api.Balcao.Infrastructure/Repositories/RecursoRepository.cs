using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class RecursoRepository(DataContext dataContext) : IRecursoRepository
    {
        public async Task InserirAsync(Recurso recurso)
        {
            await dataContext.AddAsync(recurso);
            await dataContext.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Recurso recurso)
        {
            dataContext.Update(recurso);
            await dataContext.SaveChangesAsync();
        }

        public async Task<List<Recurso>> ObterTodosAsync()
        {
            return await dataContext.Set<Recurso>()
                .OrderBy(r => r.Nome)
                .ToListAsync();
        }

        public async Task<Recurso?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Recurso>()
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        //Na edição, o próprio recurso não conta como repetido
        public async Task<bool> ExisteNomeAsync(string nome, Guid idIgnorado)
        {
            return await dataContext.Set<Recurso>()
                .AnyAsync(r => r.Nome == nome && r.Id != idIgnorado);
        }
    }
}
