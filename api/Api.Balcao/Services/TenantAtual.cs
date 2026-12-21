using Api.Balcao.Domain.Interfaces;
using System.Security.Claims;

namespace Api.Balcao.Services
{
    /// <summary>
    /// Lê a empresa (claim "tenantId") e o usuário (claim "sub") do JWT da requisição.
    /// </summary>
    public class TenantAtual(IHttpContextAccessor httpContextAccessor) : ITenantAtual
    {
        public Guid? TenantId => LerGuid("tenantId");

        //O ASP.NET troca o nome do claim "sub" por ClaimTypes.NameIdentifier ao ler o token
        public Guid? UsuarioId => LerGuid(ClaimTypes.NameIdentifier) ?? LerGuid("sub");

        private Guid? LerGuid(string claim)
        {
            var valor = httpContextAccessor.HttpContext?.User.FindFirst(claim)?.Value;
            return Guid.TryParse(valor, out var id) ? id : null;
        }
    }
}
