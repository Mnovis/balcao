namespace Api.Balcao.Application.DTOs
{
    /// <summary>
    /// nome só é usado quando a pessoa ainda não tem conta no Balcão.
    /// </summary>
    public record AceitarConviteRequest(
            string? nome,
            string senha
        );
}
