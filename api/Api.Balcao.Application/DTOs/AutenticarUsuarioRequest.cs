namespace Api.Balcao.Application.DTOs
{
    /// <summary>
    /// empresaId só é preciso para quem está em mais de uma empresa: escolhe em qual entrar.
    /// </summary>
    public record AutenticarUsuarioRequest(
            string email,
            string senha,
            Guid? empresaId = null
        );
}
