namespace Api.Balcao.Domain.Enums
{
    /// <summary>
    /// Orçamento fica Aberto até virar pedido. Pedido anda: Recebido, EmPreparo, Pronto, Entregue.
    /// Qualquer um dos dois pode ser Cancelado antes do fim.
    /// </summary>
    public enum StatusPedido
    {
        Aberto = 1,
        Recebido = 2,
        EmPreparo = 3,
        Pronto = 4,
        Entregue = 5,
        Cancelado = 6
    }
}
