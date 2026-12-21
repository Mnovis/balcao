namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// Informa quem está logado: a empresa e o usuário. Implementado na Api, lendo os claims do JWT.
    /// </summary>
    public interface ITenantAtual
    {
        /// <summary>
        /// Nulo quando não há usuário logado (ex.: criar conta, autenticar).
        /// </summary>
        Guid? TenantId { get; }

        /// <summary>
        /// Id do usuário logado (claim "sub"). Nulo sem login.
        /// </summary>
        Guid? UsuarioId { get; }
    }
}
