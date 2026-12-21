using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Models;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class LancamentoRepository(DataContext dataContext) : ILancamentoRepository
    {
        public async Task InserirAsync(Lancamento lancamento)
        {
            await dataContext.AddAsync(lancamento);
            await dataContext.SaveChangesAsync();
        }

        //O lançamento chega rastreado pelo ObterPorIdAsync, então basta gravar
        public async Task AtualizarAsync(Lancamento lancamento)
        {
            await dataContext.SaveChangesAsync();
        }

        public async Task ExcluirAsync(Lancamento lancamento)
        {
            dataContext.Remove(lancamento);
            await dataContext.SaveChangesAsync();
        }

        public async Task<Lancamento?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Lancamento>()
                .Include(l => l.Cliente)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task<List<Lancamento>> ObterDoPeriodoAsync(DateOnly de, DateOnly ate)
        {
            return await dataContext.Set<Lancamento>()
                .Include(l => l.Cliente)
                .Where(l => l.Vencimento >= de && l.Vencimento < ate)
                .OrderBy(l => l.Vencimento).ThenBy(l => l.Descricao)
                .AsNoTracking()
                .ToListAsync();
        }

        //Uma consulta só, com SUM(CASE ...) no banco: nenhuma linha vem para a memória para ser somada
        public async Task<ResumoDoMes> ObterResumoAsync(DateOnly de, DateOnly ate, DateOnly hoje)
        {
            var resumo = await dataContext.Set<Lancamento>()
                .Where(l => l.Vencimento >= de && l.Vencimento < ate)
                .GroupBy(l => 1)
                .Select(g => new ResumoDoMes(
                    g.Sum(l => l.Tipo == TipoLancamento.Receita && l.PagoEm != null ? l.Valor : 0),
                    g.Sum(l => l.Tipo == TipoLancamento.Receita && l.PagoEm == null ? l.Valor : 0),
                    g.Sum(l => l.Tipo == TipoLancamento.Receita && l.PagoEm == null && l.Vencimento < hoje ? l.Valor : 0),
                    g.Sum(l => l.Tipo == TipoLancamento.Despesa && l.PagoEm != null ? l.Valor : 0),
                    g.Sum(l => l.Tipo == TipoLancamento.Despesa && l.PagoEm == null ? l.Valor : 0),
                    g.Sum(l => l.Tipo == TipoLancamento.Despesa && l.PagoEm == null && l.Vencimento < hoje ? l.Valor : 0)))
                .FirstOrDefaultAsync();

            return resumo ?? new ResumoDoMes(0, 0, 0, 0, 0, 0);
        }

        public async Task<bool> ExisteDoClienteAsync(Guid clienteId)
        {
            return await dataContext.Set<Lancamento>().AnyAsync(l => l.ClienteId == clienteId);
        }

        public async Task<bool> ExisteDoPedidoAsync(Guid pedidoId)
        {
            return await dataContext.Set<Lancamento>().AnyAsync(l => l.PedidoId == pedidoId);
        }

        public async Task<bool> ExisteDaMensalidadeNoMesAsync(Guid mensalidadeId, DateOnly vencimento)
        {
            var inicioDoMes = new DateOnly(vencimento.Year, vencimento.Month, 1);
            var fimDoMes = inicioDoMes.AddMonths(1);

            return await dataContext.Set<Lancamento>()
                .AnyAsync(l => l.MensalidadeId == mensalidadeId && l.Vencimento >= inicioDoMes && l.Vencimento < fimDoMes);
        }

        //Rastreadas (sem AsNoTracking): a tarefa marca o aviso em cada uma depois do envio
        public async Task<List<Lancamento>> ObterMensalidadesVencidasSemAvisoAsync(DateOnly hoje)
        {
            return await dataContext.Set<Lancamento>()
                .Include(l => l.Cliente)
                .Where(l => l.MensalidadeId != null && l.PagoEm == null && l.Vencimento < hoje
                    && l.AvisoVencidoEnviadoEm == null && l.Cliente!.Email != null)
                .OrderBy(l => l.Vencimento)
                .ToListAsync();
        }
    }
}
