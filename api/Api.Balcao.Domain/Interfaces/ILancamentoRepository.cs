using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Models;

namespace Api.Balcao.Domain.Interfaces
{
    public interface ILancamentoRepository
    {
        #region Métodos Abstratos

        Task InserirAsync(Lancamento lancamento);
        Task AtualizarAsync(Lancamento lancamento);
        Task ExcluirAsync(Lancamento lancamento);
        Task<Lancamento?> ObterPorIdAsync(Guid id);

        /// <summary>
        /// Lançamentos com vencimento em [de, ate), com o cliente.
        /// </summary>
        Task<List<Lancamento>> ObterDoPeriodoAsync(DateOnly de, DateOnly ate);

        Task<ResumoDoMes> ObterResumoAsync(DateOnly de, DateOnly ate, DateOnly hoje);
        Task<bool> ExisteDoClienteAsync(Guid clienteId);
        Task<bool> ExisteDoPedidoAsync(Guid pedidoId);

        /// <summary>
        /// Se a mensalidade já tem lançamento no mês deste vencimento (mesmo com outro dia, se o dia mudou).
        /// </summary>
        Task<bool> ExisteDaMensalidadeNoMesAsync(Guid mensalidadeId, DateOnly vencimento);

        /// <summary>
        /// Mensalidades não pagas, vencidas antes de hoje, de cliente com e-mail e ainda sem aviso. Com o cliente.
        /// </summary>
        Task<List<Lancamento>> ObterMensalidadesVencidasSemAvisoAsync(DateOnly hoje);

        #endregion
    }
}
