using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class PedidoRepository(DataContext dataContext) : IPedidoRepository
    {
        public async Task InserirAsync(Pedido pedido)
        {
            await dataContext.AddAsync(pedido);
            await dataContext.SaveChangesAsync();
        }

        //O pedido veio do ObterPorIdAsync e o EF já acompanha as mudanças: basta salvar
        public async Task AtualizarAsync(Pedido pedido)
        {
            await dataContext.SaveChangesAsync();
        }

        public async Task<List<Pedido>> ObterTodosAsync(TipoPedido? tipo, StatusPedido? status)
        {
            var consulta = dataContext.Set<Pedido>().Include(p => p.Itens).AsQueryable();

            if (tipo is not null) consulta = consulta.Where(p => p.Tipo == tipo);
            if (status is not null) consulta = consulta.Where(p => p.Status == status);

            return await consulta
                .OrderByDescending(p => p.DataCadastro)
                .ToListAsync();
        }

        public async Task<Pedido?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Pedido>()
                .Include(p => p.Itens)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<bool> ExisteDoClienteAsync(Guid clienteId)
        {
            return await dataContext.Set<Pedido>().AnyAsync(p => p.ClienteId == clienteId);
        }

        //Trava o pedido até o fim da transação: dois cancelamentos ao mesmo tempo
        //não devolvem o estoque duas vezes, porque o segundo espera e já lê "cancelado"
        public async Task TravarAsync(Guid id)
        {
            await dataContext.Database.ExecuteSqlAsync($"SELECT 1 FROM \"PEDIDOS\" WHERE \"ID\" = {id} FOR UPDATE");
        }
    }
}
