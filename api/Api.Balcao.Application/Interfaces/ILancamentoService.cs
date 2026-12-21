using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface ILancamentoService
    {
        #region Métodos Abstratos

        Task<LancamentoResponse> CriarLancamento(LancamentoRequest request);
        Task<LancamentoResponse> AtualizarLancamento(Guid id, LancamentoRequest request);
        Task<LancamentoResponse> ExcluirLancamento(Guid id);
        Task<LancamentoResponse> PagarLancamento(Guid id);
        Task<LancamentoResponse> ObterLancamentoPorId(Guid id);
        Task<List<LancamentoResponse>> ObterLancamentosDoMes(string? mes, string? tipo, string? situacao);
        Task<ResumoDoMesResponse> ObterResumoDoMes(string? mes);

        #endregion
    }
}
