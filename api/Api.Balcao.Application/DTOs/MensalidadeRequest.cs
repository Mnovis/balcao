namespace Api.Balcao.Application.DTOs
{
    public record MensalidadeRequest(
            Guid clienteId,
            string descricao,
            decimal valor,
            int diaVencimento //1 a 28
        );
}
