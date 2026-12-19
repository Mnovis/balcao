using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class ModuloAtivoRepository(DataContext dataContext) : IModuloAtivoRepository
    {
        public async Task InserirAsync(ModuloAtivo moduloAtivo)
        {
            await dataContext.AddAsync(moduloAtivo);
            await dataContext.SaveChangesAsync();
        }

        public async Task AtualizarAsync(ModuloAtivo moduloAtivo)
        {
            dataContext.Update(moduloAtivo);
            await dataContext.SaveChangesAsync();
        }

        public async Task<List<ModuloAtivo>> ObterTodosAsync()
        {
            return await dataContext.Set<ModuloAtivo>().ToListAsync();
        }

        public async Task<ModuloAtivo?> ObterPorModuloAsync(Modulo modulo)
        {
            return await dataContext.Set<ModuloAtivo>()
                .FirstOrDefaultAsync(m => m.Modulo == modulo);
        }

        //Sem linha, o módulo está ligado; só uma linha com ATIVO = false desliga
        public async Task<bool> EstaLigadoAsync(Modulo modulo)
        {
            return !await dataContext.Set<ModuloAtivo>()
                .AnyAsync(m => m.Modulo == modulo && !m.Ativo);
        }
    }
}
