namespace Api.Balcao.Application.DTOs
{
    /// <summary>
    /// Com uma empresa só (ou com a empresa escolhida), traz o token daquela empresa.
    /// Com várias e nenhuma escolhida, accessToken, empresaId, empresa, perfil e dataHoraExpiracao
    /// vêm nulos e o front pede a escolha a partir da lista "empresas".
    /// </summary>
    public record AutenticarUsuarioResponse(
            Guid id,
            string nome,
            string email,
            Guid? empresaId,
            string? empresa,
            string? perfil,
            DateTime dataHoraAcesso,
            DateTime? dataHoraExpiracao,
            string? accessToken,
            List<EmpresaDoUsuarioResponse> empresas
        );

    public record EmpresaDoUsuarioResponse(
            Guid empresaId,
            string empresa,
            string perfil
        );
}
