namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Serve para o hambúrguer e para o saco de cimento. Produto não é apagado, é desativado,
    /// porque pedidos e movimentos de estoque antigos apontam para ele.
    /// </summary>
    public class Produto
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona do produto. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public string Nome { get; set; } = string.Empty;

        /// <summary>
        /// Código interno opcional, único dentro da empresa.
        /// </summary>
        public string? Sku { get; set; }

        public decimal Preco { get; set; }
        public decimal? Custo { get; set; }

        /// <summary>
        /// Unidade de venda e de estoque: un, kg, saco, m³...
        /// </summary>
        public string Unidade { get; set; } = string.Empty;

        public decimal EstoqueMinimo { get; set; }

        /// <summary>
        /// O pão e o cimento controlam estoque; o lanche feito na hora, não.
        /// </summary>
        public bool ControlaEstoque { get; set; }

        public bool Ativo { get; set; } = true;
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
    }
}
