using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using System.Globalization;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Cada entrada, saída ou ajuste do estoque. O saldo do produto é a soma das quantidades,
    /// então sempre dá para saber por que o número mudou. Movimento não é editado nem apagado.
    /// </summary>
    public class MovimentoEstoque
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona do movimento. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public Guid ProdutoId { get; set; }
        public TipoMovimento Tipo { get; set; }

        /// <summary>
        /// Com sinal: entrada positiva, saída negativa, ajuste para cima ou para baixo.
        /// </summary>
        public decimal Quantidade { get; set; }

        public string? Motivo { get; set; }

        /// <summary>
        /// Pedido que gerou a saída (ou a devolução, no cancelamento). Nulo nos lançamentos manuais.
        /// </summary>
        public Guid? PedidoId { get; set; }

        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Monta o movimento com o sinal certo: na saída, quem chama informa a quantidade positiva.
        /// </summary>
        public static MovimentoEstoque Criar(Guid produtoId, TipoMovimento tipo, decimal quantidade, string? motivo, Guid? pedidoId = null)
        {
            return new MovimentoEstoque
            {
                ProdutoId = produtoId,
                Tipo = tipo,
                Quantidade = tipo == TipoMovimento.Saida ? -quantidade : quantidade,
                Motivo = motivo,
                PedidoId = pedidoId
            };
        }

        /// <summary>
        /// Regra do estoque: o saldo nunca fica negativo. Quem chama precisa ter travado o produto,
        /// para o saldo não mudar entre a conferência e a gravação.
        /// </summary>
        public void GarantirSaldoSuficiente(decimal saldoAtual)
        {
            if (saldoAtual + Quantidade < 0)
            {
                throw new ConflitoException($"Estoque insuficiente: o saldo é {Numero(saldoAtual)} e o movimento tira {Numero(-Quantidade)}.");
            }
        }

        //Número no formato brasileiro (5,5), sem depender do idioma do servidor
        private static string Numero(decimal valor) => valor.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
