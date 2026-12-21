namespace Api.Balcao.Application.DTOs
{
    public record ConviteResponse(
            Guid id,
            string email,
            string perfil,
            DateTime dataCadastro,
            DateTime expiraEm
        );
}
