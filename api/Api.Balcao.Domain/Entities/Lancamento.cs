using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Uma receita ou despesa do caixa. O vencimento é um dia do calendário (date, sem hora);
    /// o pagamento é um instante (UTC), como as outras datas do sistema.
    /// </summary>
    public class Lancamento
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona do lançamento. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public TipoLancamento Tipo { get; set; }
        public string Descricao { get; set; } = string.Empty;

        /// <summary>
        /// Texto curto (Venda, Mensalidade, Aluguel...): a tela sugere, mas aceita qualquer um.
        /// </summary>
        public string Categoria { get; set; } = string.Empty;

        public decimal Valor { get; set; }
        public DateOnly Vencimento { get; set; }

        /// <summary>
        /// Nulo enquanto está em aberto.
        /// </summary>
        public DateTime? PagoEm { get; set; }

        public Guid? ClienteId { get; set; }

        /// <summary>
        /// Preenchido quando a receita veio de um pedido entregue: ela só muda pelo pedido.
        /// </summary>
        public Guid? PedidoId { get; set; }

        /// <summary>
        /// Preenchido quando o lançamento é o mês de uma mensalidade.
        /// </summary>
        public Guid? MensalidadeId { get; set; }

        /// <summary>
        /// Quando o cliente recebeu o aviso de mensalidade vencida: o aviso sai uma vez só.
        /// </summary>
        public DateTime? AvisoVencidoEnviadoEm { get; set; }

        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        public Cliente? Cliente { get; set; }

        /// <summary>
        /// A receita já paga de um pedido entregue. "feitoEm" já vem no horário de Brasília, para a descrição.
        /// </summary>
        public static Lancamento DaVenda(Guid pedidoId, Guid? clienteId, decimal total, DateTime feitoEm, DateOnly hoje, DateTime agora) => new()
        {
            Tipo = TipoLancamento.Receita,
            Descricao = $"Pedido de {feitoEm:dd/MM} às {feitoEm:HH:mm}",
            Categoria = "Venda",
            Valor = total,
            Vencimento = hoje,
            PagoEm = agora,
            ClienteId = clienteId,
            PedidoId = pedidoId
        };

        public bool Pago => PagoEm != null;

        /// <summary>
        /// Vencido: não pago e com vencimento antes de hoje (hoje no calendário de Brasília).
        /// </summary>
        public bool VencidoEm(DateOnly hoje) => !Pago && Vencimento < hoje;

        public void Pagar(DateTime agora)
        {
            GarantirEditavel("dar baixa em");
            PagoEm = agora;
        }

        /// <summary>
        /// Lançamento pago não muda: o caixa do mês não pode mudar sem ninguém ver.
        /// A receita de um pedido também não: ela acompanha o pedido.
        /// </summary>
        public void GarantirEditavel(string acao)
        {
            if (PedidoId != null)
            {
                throw new ConflitoException($"Não é possível {acao} a receita de um pedido: ela vem do pedido entregue.");
            }

            if (Pago)
            {
                throw new ConflitoException($"Não é possível {acao} um lançamento já pago.");
            }
        }
    }
}
