namespace Api.Balcao.Application.DTOs
{
    public record CriarContaResponse(
            string mensagem,
            Guid empresaId,
            string empresa,
            string slug,
            Guid usuarioId,
            string nome,
            string email,
            string perfil,
            DateTime dataHoraCriacao
        );
}
