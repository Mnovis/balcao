using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Models;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    /// <summary>
    /// Cada método é um SELECT com GROUP BY: o banco soma e devolve poucas linhas.
    /// Não precisam de "where TenantId": o filtro global do DataContext vale em todas as tabelas.
    /// </summary>
    public class RelatorioRepository(DataContext dataContext) : IRelatorioRepository
    {
        //O dia de um instante é o dia de Brasília. O Npgsql traduz o ConvertTimeBySystemTimeZoneId
        //para "AT TIME ZONE 'America/Sao_Paulo'" no SQL: a conversão roda no banco, com o fuso de verdade
        private const string Fuso = "America/Sao_Paulo";

        public async Task<List<ValorPorDia>> ReceitasRecebidasPorDiaAsync(DateTime de, DateTime ate)
        {
            var dias = await dataContext.Set<Lancamento>()
                .Where(l => l.Tipo == TipoLancamento.Receita && l.PagoEm >= de && l.PagoEm < ate)
                .GroupBy(l => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(l.PagoEm!.Value, Fuso).Date)
                .Select(g => new { Dia = g.Key, Valor = g.Sum(l => l.Valor) })
                .ToListAsync();

            return dias.Select(d => new ValorPorDia(DateOnly.FromDateTime(d.Dia), d.Valor)).ToList();
        }

        //Pedidos feitos no período (orçamentos ficam de fora), contados por status
        public async Task<List<QuantidadePorStatus>> PedidosPorStatusAsync(DateTime de, DateTime ate)
        {
            return await dataContext.Set<Pedido>()
                .Where(p => p.Tipo == TipoPedido.Pedido && p.DataCadastro >= de && p.DataCadastro < ate)
                .GroupBy(p => p.Status)
                .Select(g => new QuantidadePorStatus(g.Key, g.Count()))
                .ToListAsync();
        }

        //Os que mais faturaram entre os pedidos feitos no período e já entregues
        public async Task<List<ProdutoVendido>> MaisVendidosAsync(DateTime de, DateTime ate, int quantos)
        {
            var produtos = await (
                from item in dataContext.Set<ItemPedido>()
                join pedido in dataContext.Set<Pedido>() on item.PedidoId equals pedido.Id
                join produto in dataContext.Set<Produto>() on item.ProdutoId equals produto.Id
                where pedido.Status == StatusPedido.Entregue && pedido.DataCadastro >= de && pedido.DataCadastro < ate
                group item by new { item.ProdutoId, produto.Nome } into g
                select new
                {
                    g.Key.Nome,
                    Quantidade = g.Sum(i => i.Quantidade),
                    Valor = g.Sum(i => Math.Round(i.Quantidade * i.PrecoUnitario, 2)) //mesmo arredondamento do item
                }
            )
            .OrderByDescending(p => p.Valor)
            .Take(quantos)
            .ToListAsync();

            return produtos.Select(p => new ProdutoVendido(p.Nome, p.Quantidade, p.Valor)).ToList();
        }

        //Horas dos horários que começam no período e não foram cancelados
        public async Task<List<HorasPorRecurso>> HorasMarcadasPorRecursoAsync(DateTime de, DateTime ate)
        {
            return await dataContext.Set<Agendamento>()
                .Where(a => a.Status != StatusAgendamento.Cancelado && a.Inicio >= de && a.Inicio < ate)
                .GroupBy(a => a.RecursoId)
                .Select(g => new HorasPorRecurso(g.Key, g.Sum(a => (a.Fim - a.Inicio).TotalHours)))
                .ToListAsync();
        }

        public async Task<List<Recurso>> RecursosAsync()
        {
            return await dataContext.Set<Recurso>().OrderBy(r => r.Nome).AsNoTracking().ToListAsync();
        }

        public async Task<List<QuantidadePorDia>> ClientesNovosPorDiaAsync(DateTime de, DateTime ate)
        {
            var dias = await dataContext.Set<Cliente>()
                .Where(c => c.DataCadastro >= de && c.DataCadastro < ate)
                .GroupBy(c => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(c.DataCadastro, Fuso).Date)
                .Select(g => new { Dia = g.Key, Quantidade = g.Count() })
                .ToListAsync();

            return dias.Select(d => new QuantidadePorDia(DateOnly.FromDateTime(d.Dia), d.Quantidade)).ToList();
        }
    }
}
