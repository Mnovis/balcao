namespace Api.Balcao.Domain.Eventos
{
    /// <summary>
    /// Avisado pelo pedido quando chega em Entregue. O pedido não sabe quem reage:
    /// hoje é o Financeiro (receita da venda); amanhã pode ser outro módulo, sem mexer no pedido.
    /// </summary>
    public record PedidoEntregue(Guid PedidoId, Guid? ClienteId, decimal Total, DateTime PedidoFeitoEm);
}
