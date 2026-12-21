using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IAgendamentoRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Agendamento agendamento);
        Task AtualizarAsync(Agendamento agendamento);
        Task<Agendamento?> ObterPorIdAsync(Guid id);

        /// <summary>
        /// Horários que encostam no período [de, ate), de qualquer status, com cliente e recurso.
        /// </summary>
        Task<List<Agendamento>> ObterDoPeriodoAsync(DateTime de, DateTime ate, Guid? recursoId);

        /// <summary>
        /// Primeiro horário não cancelado do recurso que se sobrepõe a [inicio, fim), ignorando o próprio.
        /// </summary>
        Task<Agendamento?> ObterConflitoAsync(Guid recursoId, DateTime inicio, DateTime fim, Guid idIgnorado);

        Task<bool> ExisteDoClienteAsync(Guid clienteId);

        /// <summary>
        /// Para a tarefa do lembrete, que roda sem login: ignora o filtro por empresa e traz cliente e recurso.
        /// </summary>
        Task<Agendamento?> ObterParaLembreteAsync(Guid id);

        #endregion
    }
}
