using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IMensalidadeService
    {
        #region Métodos Abstratos

        Task<MensalidadeResponse> CriarMensalidade(MensalidadeRequest request);
        Task<MensalidadeResponse> AtualizarMensalidade(Guid id, MensalidadeRequest request);
        Task<MensalidadeResponse> AlterarSituacaoMensalidade(Guid id, bool ativa);
        Task<MensalidadeResponse> ObterMensalidadePorId(Guid id);
        Task<List<MensalidadeResponse>> ObterTodasMensalidades();

        /// <summary>
        /// Gera o lançamento do mês de "hoje" para cada mensalidade ativa que ainda não tem. Usado pela tarefa da manhã.
        /// </summary>
        Task GerarMensalidadesDoMes(DateOnly hoje);

        #endregion
    }
}
