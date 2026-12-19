using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class MovimentoEstoqueRepository(DataContext dataContext) : IMovimentoEstoqueRepository
    {
        public async Task InserirAsync(MovimentoEstoque movimento)
        {
            await dataContext.AddAsync(movimento);
            await dataContext.SaveChangesAsync();
        }

        public async Task<List<MovimentoEstoque>> ObterPorProdutoAsync(Guid produtoId)
        {
            return await dataContext.Set<MovimentoEstoque>()
                .Where(m => m.ProdutoId == produtoId)
                .OrderBy(m => m.DataCadastro)
                .ToListAsync();
        }

        public async Task<List<MovimentoEstoque>> ObterPorPedidoAsync(Guid pedidoId)
        {
            return await dataContext.Set<MovimentoEstoque>()
                .Where(m => m.PedidoId == pedidoId)
                .ToListAsync();
        }

        //Saldo = soma das quantidades (entradas positivas, saídas negativas)
        public async Task<decimal> ObterSaldoAsync(Guid produtoId)
        {
            return await dataContext.Set<MovimentoEstoque>()
                .Where(m => m.ProdutoId == produtoId)
                .SumAsync(m => m.Quantidade);
        }

        //ponytail: soma todos os movimentos a cada listagem. Se ficar lento,
        //guardar o saldo numa coluna do produto, como diz o plano.
        public async Task<Dictionary<Guid, decimal>> ObterSaldosAsync()
        {
            return await dataContext.Set<MovimentoEstoque>()
                .GroupBy(m => m.ProdutoId)
                .Select(g => new { ProdutoId = g.Key, Saldo = g.Sum(m => m.Quantidade) })
                .ToDictionaryAsync(s => s.ProdutoId, s => s.Saldo);
        }
    }
}
