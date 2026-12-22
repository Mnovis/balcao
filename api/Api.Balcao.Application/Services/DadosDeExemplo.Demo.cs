using Api.Balcao.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// A demonstração pública: qualquer visitante pode mexer nos dados, então uma vez por dia
    /// tudo volta aos exemplos. Só roda com Demo:Ativa=true (no ar), nunca no Docker do computador.
    /// </summary>
    public partial class DadosDeExemplo
    {
        //Exemplos com mais de 20 horas são renovados (a checagem da madrugada pega o "ontem")
        public static readonly TimeSpan IdadeParaRenovar = TimeSpan.FromHours(20);

        //Tabelas que o apagar não toca: o histórico das migrations e os papéis (criados pela migration)
        private static readonly string[] TabelasQueFicam = ["__EFMigrationsHistory", "PERFIS"];

        /// <summary>
        /// Apaga todos os dados de negócio (inclusive as contas que visitantes criaram) e recria os exemplos,
        /// se eles têm mais de 20 horas. Banco vazio: só cria. Devolve true quando renovou.
        /// </summary>
        public async Task<bool> RenovarAsync(string senha, string? senhaDoAdmin, DateTime agora)
        {
            if (!await PrecisaRenovarAsync(agora)) return false;

            //Tudo numa transação: se algo falhar, o banco fica como estava (nunca vazio pela metade)
            await using var transacao = await dataContext.Database.BeginTransactionAsync();

            //Uma renovação por vez: a da subida e a da madrugada nunca rodam juntas
            await dataContext.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(20261221)");
            if (!await PrecisaRenovarAsync(agora)) return false; //a outra acabou de renovar

            #region Apagar os dados de negócio

            //As tabelas vêm do catálogo do PostgreSQL: uma tabela nova entra sem mudar este código.
            //Só o esquema "public": a fila do Hangfire fica no esquema "hangfire" e não é tocada.
            var tabelas = await dataContext.Database
                .SqlQueryRaw<string>("SELECT tablename AS \"Value\" FROM pg_tables WHERE schemaname = 'public'")
                .ToListAsync();
            var apagar = tabelas.Except(TabelasQueFicam).Select(tabela => $"\"{tabela}\"");

            await dataContext.Database.ExecuteSqlRawAsync($"TRUNCATE TABLE {string.Join(", ", apagar)} CASCADE");
            dataContext.ChangeTracker.Clear();

            #endregion

            await CriarEmpresasAsync(senha, senhaDoAdmin);

            await transacao.CommitAsync();
            return true;
        }

        //A empresa mais antiga diz quando foi a última renovação (as dos visitantes são sempre mais novas)
        private async Task<bool> PrecisaRenovarAsync(DateTime agora)
        {
            var maisAntiga = await dataContext.Set<Empresa>().MinAsync(e => (DateTime?)e.DataCadastro);
            return maisAntiga is null || agora - maisAntiga >= IdadeParaRenovar;
        }
    }
}
