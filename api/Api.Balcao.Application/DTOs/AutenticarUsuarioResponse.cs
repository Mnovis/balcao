namespace Api.Balcao.Application.DTOs
{
    public record AutenticarUsuarioResponse(
            Guid id,
            string nome,
            string email,
            Guid empresaId,
            string empresa,
            string perfil,
            DateTime dataHoraAcesso,
            DateTime dataHoraExpiracao,
            string accessToken
        );
}
