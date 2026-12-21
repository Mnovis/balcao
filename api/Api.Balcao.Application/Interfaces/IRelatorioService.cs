using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IRelatorioService
    {
        #region Métodos Abstratos

        /// <summary>
        /// Painel de [de, ate], dias de Brasília com os dois inclusos. Sem datas: os últimos 30 dias.
        /// </summary>
        Task<PainelResponse> ObterPainel(DateOnly? de, DateOnly? ate);

        #endregion
    }
}
