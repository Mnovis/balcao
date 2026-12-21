namespace Api.Balcao.Application.DTOs
{
    public record RedefinirSenhaRequest(
            string token,
            string senha
        );
}
