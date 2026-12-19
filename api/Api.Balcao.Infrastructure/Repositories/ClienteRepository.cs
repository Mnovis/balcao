using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class ClienteRepository(DataContext dataContext) : IClienteRepository
    {
        public async Task InserirAsync(Cliente cliente)
        {
            await dataContext.AddAsync(cliente);
            await dataContext.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Cliente cliente)
        {
            dataContext.Update(cliente);
            await dataContext.SaveChangesAsync();
        }

        public async Task ExcluirAsync(Cliente cliente)
        {
            dataContext.Remove(cliente);
            await dataContext.SaveChangesAsync();
        }

        public async Task<List<Cliente>> ObterTodosAsync()
        {
            return await dataContext.Set<Cliente>()
                .OrderBy(c => c.Nome)
                .ToListAsync();
        }

        public async Task<Cliente?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Cliente>()
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<List<Cliente>> ObterPorIdsAsync(IEnumerable<Guid> ids)
        {
            return await dataContext.Set<Cliente>()
                .Where(c => ids.Contains(c.Id))
                .ToListAsync();
        }
    }
}
