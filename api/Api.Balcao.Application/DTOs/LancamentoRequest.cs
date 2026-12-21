namespace Api.Balcao.Application.DTOs
{
    //Não tem TenantId nem data de pagamento: a empresa vem do token, e a baixa tem endpoint próprio
    public record LancamentoRequest(
            string tipo, //Receita ou Despesa
            string descricao,
            string categoria,
            decimal valor,
            DateOnly vencimento, //"2026-12-10": um dia do calendário, sem hora
            Guid? clienteId
        );
}
