using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //Com login, o filtro global do DataContext deixa só a assinatura da empresa do token
    public class AssinaturaRepository(DataContext dataContext) : IAssinaturaRepository
    {
        public async Task<Assinatura?> ObterAsync()
        {
            return await dataContext.Set<Assinatura>().FirstOrDefaultAsync();
        }

        public async Task<bool> ProValeAsync()
        {
            var assinatura = await dataContext.Set<Assinatura>().AsNoTracking().FirstOrDefaultAsync();
            return assinatura?.ProValeEm(DateTime.UtcNow) ?? false;
        }
    }
}
