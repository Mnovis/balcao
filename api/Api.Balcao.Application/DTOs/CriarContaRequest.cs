namespace Api.Balcao.Application.DTOs
{
    public record CriarContaRequest(
            string nomeEmpresa,
            string segmento,
            string nome,
            string email,
            string senha
        );
}
