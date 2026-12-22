using Api.Balcao.Application.Services;

namespace Api.Balcao.Services
{
    /// <summary>
    /// Com Demo:Ativa, confere a cada 30 minutos se a demonstração precisa voltar aos exemplos.
    /// Só renova de madrugada (3h às 6h de Brasília), para ninguém ver os dados sumirem no meio do uso.
    /// A renovação da subida da API (Program.cs) cobre os dias em que ela dormiu a madrugada inteira.
    /// </summary>
    public class RenovacaoDaDemo(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<RenovacaoDaDemo> logger)
        : BackgroundService
    {
        private static readonly TimeZoneInfo Brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var relogio = new PeriodicTimer(TimeSpan.FromMinutes(30));

            while (await relogio.WaitForNextTickAsync(stoppingToken))
            {
                var hora = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Brasilia).Hour;
                if (hora is < 3 or >= 6) continue;

                try
                {
                    using var scope = scopes.CreateScope();
                    var renovou = await scope.ServiceProvider.GetRequiredService<DadosDeExemplo>().RenovarAsync(
                        configuration["Banco:SenhaDosExemplos"]!, configuration["Banco:SenhaDoAdmin"], DateTime.UtcNow);
                    if (renovou) logger.LogInformation("Demonstração renovada: os exemplos voltaram ao início");
                }
                catch (Exception erro)
                {
                    //Uma falha não derruba a API: tenta de novo daqui a 30 minutos
                    logger.LogError(erro, "Falha ao renovar a demonstração");
                }
            }
        }
    }
}
