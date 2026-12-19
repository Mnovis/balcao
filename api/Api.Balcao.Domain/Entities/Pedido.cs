using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Pedido ou orçamento com os seus itens. As regras de status moram aqui, não no service:
    /// quem tentar um passo proibido recebe ConflitoException (409 na API).
    /// </summary>
    public class Pedido
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona do pedido. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public TipoPedido Tipo { get; set; }
        public StatusPedido Status { get; set; }

        /// <summary>
        /// Opcional no pedido (quem compra no balcão nem sempre é cadastrado), obrigatório no orçamento.
        /// </summary>
        public Guid? ClienteId { get; set; }

        public string? Observacoes { get; set; }
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;
        public DateTime DataAtualizacao { get; set; } = DateTime.UtcNow;

        public List<ItemPedido> Itens { get; set; } = new();

        public decimal Total => Itens.Sum(i => i.Total);

        /// <summary>
        /// Pedido nasce Recebido (já confirmado); orçamento nasce Aberto.
        /// </summary>
        public static Pedido Criar(TipoPedido tipo, Guid? clienteId, string? observacoes)
        {
            return new Pedido
            {
                Tipo = tipo,
                Status = tipo == TipoPedido.Orcamento ? StatusPedido.Aberto : StatusPedido.Recebido,
                ClienteId = clienteId,
                Observacoes = observacoes
            };
        }

        /// <summary>
        /// Guarda o preço do dia. O mesmo produto duas vezes vira um item só, com as quantidades somadas.
        /// </summary>
        public void AdicionarItem(Guid produtoId, decimal quantidade, decimal precoUnitario)
        {
            if (Status is not (StatusPedido.Aberto or StatusPedido.Recebido))
            {
                throw new ConflitoException($"Não é possível incluir itens em um pedido {NomeDoStatus(Status)}.");
            }

            var existente = Itens.FirstOrDefault(i => i.ProdutoId == produtoId);
            if (existente is not null)
            {
                existente.Quantidade += quantidade;
                return;
            }

            Itens.Add(new ItemPedido
            {
                PedidoId = Id,
                ProdutoId = produtoId,
                Quantidade = quantidade,
                PrecoUnitario = precoUnitario
            });
        }

        /// <summary>
        /// Próximo passo do pedido: Recebido, Em preparo, Pronto, Entregue.
        /// </summary>
        public void Avancar()
        {
            if (Tipo == TipoPedido.Orcamento && Status == StatusPedido.Aberto)
            {
                throw new ConflitoException("Orçamento não avança de status: transforme em pedido primeiro.");
            }

            Status = Status switch
            {
                StatusPedido.Recebido => StatusPedido.EmPreparo,
                StatusPedido.EmPreparo => StatusPedido.Pronto,
                StatusPedido.Pronto => StatusPedido.Entregue,
                _ => throw new ConflitoException($"Não é possível avançar um pedido {NomeDoStatus(Status)}.")
            };
            DataAtualizacao = DateTime.UtcNow;
        }

        /// <summary>
        /// Cancela antes da entrega. Quem chama devolve o estoque se era um pedido (orçamento não baixou nada).
        /// </summary>
        public void Cancelar()
        {
            if (Status is StatusPedido.Entregue or StatusPedido.Cancelado)
            {
                throw new ConflitoException($"Não é possível cancelar um pedido {NomeDoStatus(Status)}.");
            }

            Status = StatusPedido.Cancelado;
            DataAtualizacao = DateTime.UtcNow;
        }

        /// <summary>
        /// O orçamento aprovado vira pedido Recebido. Quem chama dá baixa no estoque.
        /// </summary>
        public void ConverterEmPedido()
        {
            if (Tipo != TipoPedido.Orcamento || Status != StatusPedido.Aberto)
            {
                throw new ConflitoException("Só um orçamento aberto pode virar pedido.");
            }

            Tipo = TipoPedido.Pedido;
            Status = StatusPedido.Recebido;
            DataAtualizacao = DateTime.UtcNow;
        }

        private static string NomeDoStatus(StatusPedido status) => status switch
        {
            StatusPedido.Aberto => "aberto",
            StatusPedido.Recebido => "recebido",
            StatusPedido.EmPreparo => "em preparo",
            StatusPedido.Pronto => "pronto",
            StatusPedido.Entregue => "entregue",
            _ => "cancelado"
        };
    }
}
