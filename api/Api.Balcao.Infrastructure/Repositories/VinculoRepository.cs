using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //VINCULOS não tem TENANT_ID (a empresa é a coluna EMPRESA_ID), então toda consulta aqui
    //recebe a empresa de quem chama e filtra por ela
    public class VinculoRepository(DataContext dataContext) : IVinculoRepository
    {
        public async Task<bool> ExisteAsync(Guid usuarioId, Guid empresaId, string perfil)
        {
            //Usa o índice único (USUARIO_ID, EMPRESA_ID): uma consulta rápida por chamada
            return await dataContext.Set<Vinculo>()
                .AnyAsync(v => v.UsuarioId == usuarioId && v.EmpresaId == empresaId && v.Perfil!.Nome == perfil);
        }

        public async Task<Vinculo?> ObterAsync(Guid usuarioId, Guid empresaId)
        {
            return await dataContext.Set<Vinculo>()
                .Include(v => v.Usuario)
                .Include(v => v.Perfil)
                .FirstOrDefaultAsync(v => v.UsuarioId == usuarioId && v.EmpresaId == empresaId);
        }

        public async Task<List<Vinculo>> ObterDaEmpresaAsync(Guid empresaId)
        {
            return await dataContext.Set<Vinculo>()
                .Include(v => v.Usuario)
                .Include(v => v.Perfil)
                .Where(v => v.EmpresaId == empresaId)
                .ToListAsync();
        }

        public async Task InserirAsync(Vinculo vinculo)
        {
            await dataContext.AddAsync(vinculo);
            await dataContext.SaveChangesAsync();
        }

        public async Task ExcluirAsync(Vinculo vinculo)
        {
            dataContext.Remove(vinculo);
            await dataContext.SaveChangesAsync();
        }
    }
}
