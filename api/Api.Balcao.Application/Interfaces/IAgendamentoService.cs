using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IAgendamentoService
    {
        #region Métodos Abstratos

        Task<AgendamentoResponse> MarcarAgendamento(AgendamentoRequest request);
        Task<AgendamentoResponse> RemarcarAgendamento(Guid id, AgendamentoRequest request);
        Task<AgendamentoResponse> ConcluirAgendamento(Guid id);
        Task<AgendamentoResponse> CancelarAgendamento(Guid id);
        Task<AgendamentoResponse> ObterAgendamentoPorId(Guid id);
        Task<List<AgendamentoResponse>> ObterAgendamentosDoPeriodo(DateTimeOffset de, DateTimeOffset ate, Guid? recursoId);

        #endregion
    }
}
