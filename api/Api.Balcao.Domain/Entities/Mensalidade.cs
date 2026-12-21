using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// A regra de uma cobrança que se repete todo mês (o plano do aluno, o aluguel do inquilino).
    /// Cada mês vira um Lancamento comum, gerado pela tarefa da manhã.
    /// </summary>
    public class Mensalidade
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona da mensalidade. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public Guid ClienteId { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public decimal Valor { get; set; }

        /// <summary>
        /// De 1 a 28, para todo mês ter esse dia.
        /// </summary>
        public int DiaVencimento { get; set; }

        public bool Ativa { get; set; } = true;
        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        public Cliente? Cliente { get; set; }

        public DateOnly VencimentoNoMesDe(DateOnly dia) => new(dia.Year, dia.Month, DiaVencimento);

        /// <summary>
        /// O lançamento de um mês. Mudar o valor depois vale para os próximos meses, não para os já gerados.
        /// </summary>
        public Lancamento GerarLancamento(DateOnly vencimento) => new()
        {
            Tipo = TipoLancamento.Receita,
            Descricao = $"{Descricao} ({vencimento:MM/yyyy})",
            Categoria = "Mensalidade",
            Valor = Valor,
            Vencimento = vencimento,
            ClienteId = ClienteId,
            MensalidadeId = Id
        };
    }
}
