using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Services
{
    /// <summary>
    /// Lê a empresa do usuário logado no claim "tenantId" do JWT.
    /// </summary>
    public class TenantAtual(IHttpContextAccessor httpContextAccessor) : ITenantAtual
    {
        public Guid? TenantId
        {
            get
            {
                var valor = httpContextAccessor.HttpContext?.User.FindFirst("tenantId")?.Value;
                return Guid.TryParse(valor, out var tenantId) ? tenantId : null;
            }
        }
    }
}
