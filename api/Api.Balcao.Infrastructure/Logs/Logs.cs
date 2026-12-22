using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Api.Balcao.Infrastructure.Logs
{
    /// <summary>
    /// Logs estruturados com Serilog, iguais na API e no worker: cada evento leva campos (rota, status, empresa)
    /// que dá para filtrar. No computador saem em texto; no ar (Logs:Json=true), uma linha JSON por evento.
    /// </summary>
    public static class Logs
    {
        private const string ChaveDaRota = "Balcao.Rota";

        public static IServiceCollection AdicionarLogs(this IServiceCollection services, IConfiguration configuration)
        {
            var json = configuration.GetValue<bool>("Logs:Json");

            //preserveStaticLogger: cada host tem o seu logger (nos testes sobem dois hosts ao mesmo tempo)
            return services.AddSerilog((provider, log) =>
            {
                log.MinimumLevel.Information()
                    //Sem o detalhe interno do ASP.NET e do EF (cada SQL): só avisos e erros deles
                    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                    .Enrich.FromLogContext()
                    //O ASP.NET põe o caminho da requisição em todo evento; o caminho pode ter o token do convite
                    .Enrich.With<SemCaminhoDaRequisicao>()
                    .ReadFrom.Services(provider); //os testes põem aqui uma caixa de logs em memória

                if (json)
                    log.WriteTo.Console(new RenderedCompactJsonFormatter());
                else
                    log.WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}");
            }, preserveStaticLogger: true);
        }

        /// <summary>
        /// Uma linha por requisição: método, rota, status, tempo e empresa do token.
        /// Registra o modelo da rota ("/api/v1/convites/{token}"), nunca o caminho de verdade:
        /// o link do convite leva o token no caminho, e token não vai para log.
        /// </summary>
        public static IApplicationBuilder UsarLogDasRequisicoes(this IApplicationBuilder app) =>
            app.UseSerilogRequestLogging(options =>
            {
                options.Logger = app.ApplicationServices.GetRequiredService<Serilog.ILogger>(); //o logger deste host, não o global
                options.MessageTemplate = "HTTP {RequestMethod} {Rota} respondeu {StatusCode} em {Elapsed:0} ms";
                options.GetMessageTemplateProperties = (http, _, elapsed, status) =>
                [
                    new LogEventProperty("RequestMethod", new ScalarValue(http.Request.Method)),
                    new LogEventProperty("Rota", new ScalarValue(http.Items[ChaveDaRota] as string ?? Rota(http.GetEndpoint()))),
                    new LogEventProperty("StatusCode", new ScalarValue(status)),
                    new LogEventProperty("Elapsed", new ScalarValue(elapsed))
                ];
                options.EnrichDiagnosticContext = (diagnostico, http) =>
                    diagnostico.Set("TenantId", http.User.FindFirst("tenantId")?.Value);
            });

        /// <summary>
        /// O tratamento de erro apaga a rota da requisição: quem trata o erro guarda a rota aqui antes.
        /// </summary>
        public static string GuardarRota(HttpContext http, Endpoint? endpoint) =>
            (string)(http.Items[ChaveDaRota] = Rota(endpoint));

        private static string Rota(Endpoint? endpoint) =>
            (endpoint as RouteEndpoint)?.RoutePattern.RawText is string modelo ? "/" + modelo.TrimStart('/') : "(sem rota)";

        private class SemCaminhoDaRequisicao : Serilog.Core.ILogEventEnricher
        {
            public void Enrich(LogEvent logEvent, Serilog.Core.ILogEventPropertyFactory propertyFactory) =>
                logEvent.RemovePropertyIfPresent("RequestPath");
        }
    }
}
