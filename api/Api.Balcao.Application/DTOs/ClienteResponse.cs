namespace Api.Balcao.Application.DTOs
{
    public record ClienteResponse(
            Guid id,
            string nome,
            string? telefone,
            string? email,
            string? observacoes,
            DateTime dataCadastro
        );
}
