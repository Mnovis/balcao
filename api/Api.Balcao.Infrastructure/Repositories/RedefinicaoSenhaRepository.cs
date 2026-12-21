using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //Tabela da plataforma (do usuário, sem TENANT_ID): não passa pelo filtro por empresa
    public class RedefinicaoSenhaRepository(DataContext dataContext) : IRedefinicaoSenhaRepository
    {
        public async Task InserirAsync(RedefinicaoSenha redefinicao)
        {
            await dataContext.AddAsync(redefinicao);
            await dataContext.SaveChangesAsync();
        }

        public async Task AtualizarAsync(RedefinicaoSenha redefinicao)
        {
            dataContext.Update(redefinicao);
            await dataContext.SaveChangesAsync();
        }

        public async Task<RedefinicaoSenha?> ObterPorTokenHashAsync(string tokenHash)
        {
            return await dataContext.Set<RedefinicaoSenha>()
                .Include(r => r.Usuario)
                .FirstOrDefaultAsync(r => r.TokenHash == tokenHash);
        }

        public async Task TravarPorTokenHashAsync(string tokenHash)
        {
            await dataContext.Database.ExecuteSqlAsync($"SELECT 1 FROM \"REDEFINICOES_SENHA\" WHERE \"TOKEN_HASH\" = {tokenHash} FOR UPDATE");
        }

        public async Task<List<RedefinicaoSenha>> ObterPendentesDoUsuarioAsync(Guid usuarioId)
        {
            var agora = DateTime.UtcNow;

            return await dataContext.Set<RedefinicaoSenha>()
                .Where(r => r.UsuarioId == usuarioId && r.UsadoEm == null && r.ExpiraEm > agora)
                .ToListAsync();
        }

        public async Task<RedefinicaoSenha?> ObterParaEnvioAsync(Guid id)
        {
            return await dataContext.Set<RedefinicaoSenha>()
                .Include(r => r.Usuario)
                .FirstOrDefaultAsync(r => r.Id == id);
        }
    }
}
