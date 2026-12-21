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

        public async Task InserirVariosAsync(IEnumerable<ModuloAtivo> modulos)
        {
            await dataContext.AddRangeAsync(modulos);
            await dataContext.SaveChangesAsync();
        }

        //Os módulos que o Dono deixou ligados. Sem linha, o módulo está ligado (empresas de antes dos planos).
        public async Task<List<Modulo>> ObterLigadosAsync()
        {
            var desligados = await dataContext.Set<ModuloAtivo>().Where(m => !m.Ativo).Select(m => m.Modulo).ToListAsync();
            return Enum.GetValues<Modulo>().Except(desligados).ToList();
        }

        //Vale de verdade: ligado pelo Dono e dentro do que o plano permite (a regra mora na Assinatura)
        public async Task<bool> EstaLigadoAsync(Modulo modulo)
        {
            var assinatura = await dataContext.Set<Assinatura>().AsNoTracking().FirstOrDefaultAsync();
            var pro = assinatura?.ProValeEm(DateTime.UtcNow) ?? false;
            return Assinatura.ModulosQueValem(await ObterLigadosAsync(), pro).Contains(modulo);
        }
    }
}
