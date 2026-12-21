using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Balcao.Infrastructure.Repositories
{
    //As consultas não precisam de "where TenantId": o filtro global do DataContext já faz isso
    public class AgendamentoRepository(DataContext dataContext) : IAgendamentoRepository
    {
        public async Task InserirAsync(Agendamento agendamento)
        {
            await dataContext.AddAsync(agendamento);
            await GravarAsync();
        }

        //O horário chega rastreado pelo ObterPorIdAsync: basta gravar. Um Update() marcaria
        //também o cliente e o recurso carregados junto, e o UPDATE iria para as três tabelas.
        public async Task AtualizarAsync(Agendamento agendamento)
        {
            //O horário chega rastreado pelo ObterPorIdAsync, então basta gravar. Um Update() marcaria
            //também o cliente e o recurso carregados junto, e o UPDATE iria para as três tabelas.
            await GravarAsync();
        }

        public async Task<Agendamento?> ObterPorIdAsync(Guid id)
        {
            return await dataContext.Set<Agendamento>()
                .Include(a => a.Cliente)
                .Include(a => a.Recurso)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<List<Agendamento>> ObterDoPeriodoAsync(DateTime de, DateTime ate, Guid? recursoId)
        {
            return await dataContext.Set<Agendamento>()
                .Include(a => a.Cliente)
                .Include(a => a.Recurso)
                .Where(a => a.Inicio < ate && a.Fim > de)
                .Where(a => recursoId == null || a.RecursoId == recursoId)
                .OrderBy(a => a.Inicio)
                .AsNoTracking()
                .ToListAsync();
        }

        //Dois intervalos [inicioA, fimA) e [inicioB, fimB) se sobrepõem quando inicioA < fimB e inicioB < fimA
        public async Task<Agendamento?> ObterConflitoAsync(Guid recursoId, DateTime inicio, DateTime fim, Guid idIgnorado)
        {
            return await dataContext.Set<Agendamento>()
                .Where(a => a.RecursoId == recursoId
                    && a.Id != idIgnorado
                    && a.Status != StatusAgendamento.Cancelado
                    && a.Inicio < fim
                    && inicio < a.Fim)
                .OrderBy(a => a.Inicio)
                .AsNoTracking()
                .FirstOrDefaultAsync();
        }

        public async Task<bool> ExisteDoClienteAsync(Guid clienteId)
        {
            return await dataContext.Set<Agendamento>().AnyAsync(a => a.ClienteId == clienteId);
        }

        //A tarefa do lembrete roda no worker, sem token, então o filtro global esconderia tudo.
        //Ela busca pelo id que a própria API pôs na fila, como o envio do convite.
        public async Task<Agendamento?> ObterParaLembreteAsync(Guid id)
        {
            return await dataContext.Set<Agendamento>()
                .IgnoreQueryFilters()
                .Include(a => a.Cliente)
                .Include(a => a.Recurso)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        //Duas marcações iguais podem passar juntas pela consulta de conflito do service. Quem barra a
        //segunda é a exclusion constraint EX_AGENDAMENTOS_SEM_SOBREPOSICAO (migration Agendamentos), com o
        //erro 23P01. Com várias ao mesmo tempo, cada uma pode esperar pela outra, e o PostgreSQL desfaz o
        //empate com o erro 40P01 (deadlock). Aí não dá para garantir que alguma passou (com muitas juntas,
        //todas podem cair), então a mensagem pede para conferir e tentar de novo. Os dois viram 409.
        //O EF Core ainda pode embrulhar o erro (o 40P01 vem dentro de uma InvalidOperationException),
        //por isso a busca do PostgresException percorre a corrente de InnerException.
        private async Task GravarAsync()
        {
            try
            {
                await dataContext.SaveChangesAsync();
            }
            catch (Exception e) when (CodigoDoPostgres(e) == PostgresErrorCodes.ExclusionViolation)
            {
                throw new ConflitoException("O recurso já tem outro horário nesse intervalo.");
            }
            catch (Exception e) when (CodigoDoPostgres(e) == PostgresErrorCodes.DeadlockDetected)
            {
                throw new ConflitoException("Outra marcação para esse recurso chegou ao mesmo tempo. Confira a agenda e tente de novo.");
            }
        }

        private static string? CodigoDoPostgres(Exception? e)
        {
            for (; e != null; e = e.InnerException)
            {
                if (e is PostgresException postgres) return postgres.SqlState;
            }
            return null;
        }
    }
}
