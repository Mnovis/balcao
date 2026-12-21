namespace Api.Balcao.Application.DTOs
{
    public record MensalidadeResponse(
            Guid id,
            Guid clienteId,
            string? clienteNome,
            string descricao,
            decimal valor,
            int diaVencimento,
            bool ativa,
            DateTime dataCadastro
        );
}
