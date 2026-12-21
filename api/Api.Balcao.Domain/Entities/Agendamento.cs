using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Um horário de um cliente num recurso (aula com o professor, visita ao imóvel).
    /// Início e fim em UTC; a conversão para Brasília acontece só na tela.
    /// O intervalo é [Inicio, Fim): um horário que termina às 15h não bate com um que começa às 15h.
    /// </summary>
    public class Agendamento
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa dona do horário. Preenchido pela API a partir do token, nunca pelo front.
        /// </summary>
        public Guid TenantId { get; set; }

        public Guid ClienteId { get; set; }
        public Guid RecursoId { get; set; }
        public DateTime Inicio { get; set; }
        public DateTime Fim { get; set; }
        public string? Observacoes { get; set; }
        public StatusAgendamento Status { get; set; } = StatusAgendamento.Marcado;

        /// <summary>
        /// Marcado quando o lembrete sai: se a tarefa rodar de novo, não manda o segundo e-mail.
        /// </summary>
        public DateTime? LembreteEnviadoEm { get; set; }

        public DateTime DataCadastro { get; set; } = DateTime.UtcNow;

        public Cliente? Cliente { get; set; }
        public Recurso? Recurso { get; set; }

        /// <summary>
        /// Troca cliente, recurso, horário e observação de um horário ainda marcado.
        /// As regras do horário (fim depois do início, sem passado) ficam no validator.
        /// </summary>
        public void Remarcar(Guid clienteId, Guid recursoId, DateTime inicio, DateTime fim, string? observacoes)
        {
            GarantirMarcado("remarcar");

            ClienteId = clienteId;
            RecursoId = recursoId;
            //Horário novo, lembrete novo: o do horário antigo não vale para este
            if (inicio != Inicio) LembreteEnviadoEm = null;

            Inicio = inicio;
            Fim = fim;
            Observacoes = observacoes;
        }

        /// <summary>
        /// Só conclui o que já começou: ninguém termina uma aula que ainda nem aconteceu.
        /// </summary>
        public void Concluir(DateTime agora)
        {
            GarantirMarcado("concluir");

            if (Inicio > agora)
            {
                throw new ConflitoException("Só é possível concluir um horário que já começou.");
            }

            Status = StatusAgendamento.Concluido;
        }

        /// <summary>
        /// Cancelado libera o recurso: outro cliente pode marcar no mesmo horário.
        /// </summary>
        public void Cancelar()
        {
            GarantirMarcado("cancelar");
            Status = StatusAgendamento.Cancelado;
        }

        private void GarantirMarcado(string acao)
        {
            if (Status != StatusAgendamento.Marcado)
            {
                var nome = Status == StatusAgendamento.Concluido ? "concluído" : "cancelado";
                throw new ConflitoException($"Não é possível {acao} um horário {nome}.");
            }
        }
    }
}
