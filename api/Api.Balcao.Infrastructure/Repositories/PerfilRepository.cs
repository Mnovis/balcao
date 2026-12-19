using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    public class PerfilRepository(DataContext dataContext) : IPerfilRepository
    {
        public async Task<Perfil?> ObterPorNomeAsync(string nome)
        {
            return await dataContext.Set<Perfil>().FirstOrDefaultAsync(p => p.Nome == nome);
        }
    }
}
