namespace Api.Balcao.Application.DTOs
{
    /// <summary>
    /// O que a página do link mostra antes do aceite. contaExistente diz se a pessoa
    /// confirma com a senha dela ou cria uma conta nova.
    /// </summary>
    public record ConvitePublicoResponse(
            string empresa,
            string perfil,
            string email,
            bool contaExistente,
            DateTime expiraEm
        );
}
