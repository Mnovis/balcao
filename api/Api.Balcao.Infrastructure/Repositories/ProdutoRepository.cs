using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class ProdutoRepository(DataContext dataContext) : IProdutoRepository
    {
        public async Task InserirAsync(Produto produto)
        {
            await dataContext.AddAsync(produto);
            await dataContext.SaveChangesAsync();
        }

        public async Task AtualizarAsync(Produto produto)
        {
            dataContext.Update(produto);
            await dataContext.SaveChangesAsync();
        }

        public async Task<List<Produto>> ObterTodosAsync()
        {
            return await dataContext.Set<Produto>()
                .OrderBy(p => p.Nome)
                .ToListAsync();
        }

        public async Task<Produto?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Produto>()
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        //Na edição, o próprio produto não conta como repetido
        public async Task<bool> ExisteSkuAsync(string sku, Guid idIgnorado)
        {
            return await dataContext.Set<Produto>()
                .AnyAsync(p => p.Sku == sku && p.Id != idIgnorado);
        }

        //Trava a linha do produto até o fim da transação (SELECT ... FOR UPDATE do PostgreSQL).
        //Uma segunda venda do mesmo produto espera aqui, e só lê o saldo depois que a primeira gravou.
        public async Task TravarAsync(Guid id)
        {
            await dataContext.Database.ExecuteSqlAsync($"SELECT 1 FROM \"PRODUTOS\" WHERE \"ID\" = {id} FOR UPDATE");
        }

        public async Task<List<Produto>> ObterPorIdsAsync(IEnumerable<Guid> ids)
        {
            return await dataContext.Set<Produto>()
                .Where(p => ids.Contains(p.Id))
                .ToListAsync();
        }
    }
}
