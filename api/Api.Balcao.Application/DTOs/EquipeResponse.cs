namespace Api.Balcao.Application.DTOs
{
    public record EquipeResponse(
            List<MembroResponse> membros,
            List<ConviteResponse> convites
        );

    public record MembroResponse(
            Guid usuarioId,
            string nome,
            string email,
            string perfil,
            DateTime desde
        );
}
