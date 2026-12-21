using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Balcao.Infrastructure.Repositories
{
    public class AssinaturaRepository(DataContext dataContext) : IAssinaturaRepository
    {
        //Com login, o filtro global do DataContext deixa só a assinatura da empresa do token
        public async Task<Assinatura?> ObterAsync()
        {
            return await dataContext.Set<Assinatura>().FirstOrDefaultAsync();
        }

        public async Task<bool> ProValeAsync()
        {
            var assinatura = await dataContext.Set<Assinatura>().AsNoTracking().FirstOrDefaultAsync();
            return assinatura?.ProValeEm(DateTime.UtcNow) ?? false;
        }

        //O webhook não tem empresa no token: estas consultas passam por cima do filtro de propósito,
        //e a empresa vem do aviso, cuja assinatura já foi conferida
        public async Task<Assinatura?> ObterPorAssinaturaDoStripeAsync(string assinaturaStripeId)
        {
            return await dataContext.Set<Assinatura>().IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.StripeSubscriptionId == assinaturaStripeId);
        }

        public async Task<Assinatura?> ObterDaEmpresaAsync(Guid empresaId)
        {
            return await dataContext.Set<Assinatura>().IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.TenantId == empresaId);
        }

        public async Task<bool> AvisoJaTratadoAsync(string avisoId)
        {
            return await dataContext.Set<AvisoDoStripe>().AnyAsync(a => a.Id == avisoId);
        }

        public async Task<bool> GravarComAvisoAsync(Assinatura assinatura, AvisoDoStripe aviso)
        {
            if (dataContext.Entry(assinatura).State == EntityState.Detached) dataContext.Add(assinatura);
            dataContext.Add(aviso);

            try
            {
                await dataContext.SaveChangesAsync(); //um SaveChanges só: a assinatura e o aviso gravam juntos
                return true;
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return false;
            }
        }
    }
}
