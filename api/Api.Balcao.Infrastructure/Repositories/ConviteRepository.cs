using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    public class ConviteRepository(DataContext dataContext) : IConviteRepository
    {
        public async Task InserirAsync(Convite convite)
        {
            await dataContext.AddAsync(convite);
            await dataContext.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Convite convite)
        {
            dataContext.Update(convite);
            await dataContext.SaveChangesAsync();
        }

        public async Task<Convite?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Convite>()
                .Include(c => c.Perfil)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<List<Convite>> ObterPendentesAsync(string? email = null)
        {
            var agora = DateTime.UtcNow;

            return await dataContext.Set<Convite>()
                .Include(c => c.Perfil)
                .Where(c => c.AceitoEm == null && c.CanceladoEm == null && c.ExpiraEm > agora)
                .Where(c => email == null || c.Email == email)
                .OrderBy(c => c.DataCadastro)
                .ToListAsync();
        }

        //As três consultas abaixo ignoram o filtro por empresa de propósito: quem abre o link
        //e o worker não têm login. O que protege aqui é o próprio token (32 bytes aleatórios),
        //e o worker só recebe o id de um convite que a API acabou de criar.
        public async Task<Convite?> ObterPorTokenHashAsync(string tokenHash)
        {
            return await dataContext.Set<Convite>()
                .IgnoreQueryFilters()
                .Include(c => c.Empresa)
                .Include(c => c.Perfil)
                .FirstOrDefaultAsync(c => c.TokenHash == tokenHash);
        }

        public async Task TravarPorTokenHashAsync(string tokenHash)
        {
            await dataContext.Database.ExecuteSqlAsync($"SELECT 1 FROM \"CONVITES\" WHERE \"TOKEN_HASH\" = {tokenHash} FOR UPDATE");
        }

        public async Task<Convite?> ObterParaEnvioAsync(Guid id)
        {
            return await dataContext.Set<Convite>()
                .IgnoreQueryFilters()
                .Include(c => c.Empresa)
                .Include(c => c.Perfil)
                .Include(c => c.ConvidadoPor)
                .FirstOrDefaultAsync(c => c.Id == id);
        }
    }
}
