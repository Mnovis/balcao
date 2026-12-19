namespace Api.Balcao.Application.DTOs
{
    public record AutenticarUsuarioRequest(
            string email,
            string senha
        );
}
