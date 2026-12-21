namespace Api.Balcao.Application.DTOs
{
    public record LancamentoResponse(
            Guid id,
            string tipo,
            string descricao,
            string categoria,
            decimal valor,
            DateOnly vencimento,
            DateTime? pagoEm,
            string situacao, //Pago, Aberto ou Vencido, pelo calendário de Brasília
            Guid? clienteId,
            string? clienteNome,
            DateTime dataCadastro
        );
}
