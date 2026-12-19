namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// Informa a empresa do usuário logado. Implementado na Api, lendo o claim "tenantId" do JWT.
    /// </summary>
    public interface ITenantAtual
    {
        /// <summary>
        /// Nulo quando não há usuário logado (ex.: criar conta, autenticar).
        /// </summary>
        Guid? TenantId { get; }
    }
}
