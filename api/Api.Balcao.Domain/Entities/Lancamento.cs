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
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        public Cliente? Cliente { get; set; }

        public bool Pago => PagoEm != null;

        /// <summary>
        /// Vencido: não pago e com vencimento antes de hoje (hoje no calendário de Brasília).
        /// </summary>
        public bool VencidoEm(DateOnly hoje) => !Pago && Vencimento < hoje;

        public void Pagar(DateTime agora)
        {
            GarantirEmAberto("dar baixa em");
            PagoEm = agora;
        }

        /// <summary>
        /// Lançamento pago não muda: o caixa do mês não pode mudar sem ninguém ver.
        /// </summary>
        public void GarantirEmAberto(string acao)
        {
            if (Pago)
            {
                throw new ConflitoException($"Não é possível {acao} um lançamento já pago.");
            }
        }
    }
}
