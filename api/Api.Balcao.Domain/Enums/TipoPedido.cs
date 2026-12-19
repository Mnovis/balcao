namespace Api.Balcao.Domain.Enums
{
    public enum TipoPedido
    {
        Pedido = 1, //venda confirmada: baixa o estoque
        Orcamento = 2 //proposta ao cliente: não mexe no estoque até virar pedido
    }
}
