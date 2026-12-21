using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    public class VinculoRepository(DataContext dataContext) : IVinculoRepository
    {
        public async Task<bool> ExisteAsync(Guid usuarioId, Guid empresaId, string perfil)
        {
            //Usa o índice único (USUARIO_ID, EMPRESA_ID): uma consulta rápida por chamada
            return await dataContext.Set<Vinculo>()
                .AnyAsync(v => v.UsuarioId == usuarioId && v.EmpresaId == empresaId && v.Perfil!.Nome == perfil);
        }
    }
}
