namespace Api.Balcao.Domain.Entities
{
    public class ItemPedido
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona do item. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public Guid PedidoId { get; set; }
        public Guid ProdutoId { get; set; }
        public decimal Quantidade { get; set; }

        /// <summary>
        /// Preço do dia da venda: se o produto mudar de preço depois, o pedido antigo não muda.
        /// </summary>
        public decimal PrecoUnitario { get; set; }

        /// <summary>
        /// Quantidade x preço, arredondado em centavos (1,5 kg x R$ 39,90 = R$ 59,85).
        /// </summary>
        public decimal Total => Math.Round(Quantidade * PrecoUnitario, 2, MidpointRounding.AwayFromZero);
    }
}
