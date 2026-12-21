using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Models;

namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// Consultas de soma e agrupamento do painel. Todo período é [de, ate) em instantes UTC,
    /// e todo "dia" volta como o dia do calendário de Brasília.
    /// </summary>
    public interface IRelatorioRepository
    {
        #region Métodos Abstratos

        Task<List<ValorPorDia>> ReceitasRecebidasPorDiaAsync(DateTime de, DateTime ate);
        Task<List<QuantidadePorStatus>> PedidosPorStatusAsync(DateTime de, DateTime ate);
        Task<List<ProdutoVendido>> MaisVendidosAsync(DateTime de, DateTime ate, int quantos);
        Task<List<HorasPorRecurso>> HorasMarcadasPorRecursoAsync(DateTime de, DateTime ate);
        Task<List<Recurso>> RecursosAsync();
        Task<List<QuantidadePorDia>> ClientesNovosPorDiaAsync(DateTime de, DateTime ate);

        /// <summary>
        /// Pedidos e orçamentos feitos no período, com os nomes do cliente e dos produtos.
        /// </summary>
        Task<List<PedidoExportado>> PedidosParaExportarAsync(DateTime de, DateTime ate);

        #endregion
    }
}
