namespace Api.Balcao.Application.DTOs
{
    //Não tem TenantId: a empresa vem do token, nunca do front
    public record ClienteRequest(
            string nome,
            string? telefone,
            string? email,
            string? observacoes
        );
}
