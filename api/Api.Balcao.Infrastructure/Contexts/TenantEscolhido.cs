using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Infrastructure.Contexts
{
    /// <summary>
    /// Empresa do escopo quando não há token (worker). Começa sem empresa: o filtro global não
    /// devolve nada e o DataContext recusa gravar registro novo, até a tarefa escolher uma empresa.
    /// Usado só no worker; na API a empresa vem sempre do token (TenantAtual).
    /// </summary>
    public class TenantEscolhido : ITenantAtual, IEscolherEmpresa
    {
        public Guid? TenantId { get; private set; }

        public Guid? UsuarioId => null;

        public void Escolher(Guid tenantId) => TenantId = tenantId;
    }
}
