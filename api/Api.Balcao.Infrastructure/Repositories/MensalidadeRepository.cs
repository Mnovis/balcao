using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class MensalidadeRepository(DataContext dataContext) : IMensalidadeRepository
    {
        public async Task InserirAsync(Mensalidade mensalidade)
        {
            await dataContext.AddAsync(mensalidade);
            await dataContext.SaveChangesAsync();
        }

        //A mensalidade chega rastreada pelo ObterPorIdAsync, então basta gravar
        public async Task AtualizarAsync(Mensalidade mensalidade)
        {
            await dataContext.SaveChangesAsync();
        }

        public async Task<Mensalidade?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Mensalidade>()
                .Include(m => m.Cliente)
                .FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task<List<Mensalidade>> ObterTodasAsync()
        {
            return await dataContext.Set<Mensalidade>()
                .Include(m => m.Cliente)
                .OrderBy(m => m.Cliente!.Nome).ThenBy(m => m.Descricao)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Mensalidade>> ObterAtivasAsync()
        {
            return await dataContext.Set<Mensalidade>()
                .Where(m => m.Ativa)
                .AsNoTracking()
                .ToListAsync();
        }
    }
}
