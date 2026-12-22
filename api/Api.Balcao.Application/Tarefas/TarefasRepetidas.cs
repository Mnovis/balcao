using Hangfire;

namespace Api.Balcao.Application.Tarefas
{
    /// <summary>
    /// Os horários das tarefas repetidas, num lugar só: quem roda as tarefas (o worker no Docker,
    /// ou a API no ar) chama este método ao subir. O Hangfire guarda no banco e só atualiza.
    /// </summary>
    public static class TarefasRepetidas
    {
        public static void Agendar(IRecurringJobManager tarefasRepetidas)
        {
            var horarioDeBrasilia = new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo") };

            tarefasRepetidas.AddOrUpdate<RotinaDoFinanceiroTarefa>(
                RotinaDoFinanceiroTarefa.Id, tarefa => tarefa.ExecutarAsync(), RotinaDoFinanceiroTarefa.Horario, horarioDeBrasilia);

            tarefasRepetidas.AddOrUpdate<AvisoEstoqueBaixoTarefa>(
                AvisoEstoqueBaixoTarefa.Id, tarefa => tarefa.ExecutarAsync(), AvisoEstoqueBaixoTarefa.Horario, horarioDeBrasilia);

            tarefasRepetidas.AddOrUpdate<ResumoSemanalTarefa>(
                ResumoSemanalTarefa.Id, tarefa => tarefa.ExecutarAsync(), ResumoSemanalTarefa.Horario, horarioDeBrasilia);
        }
    }
}
