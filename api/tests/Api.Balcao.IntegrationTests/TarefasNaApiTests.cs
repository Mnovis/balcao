using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Hangfire;
using Hangfire.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// No ar não há worker: com Tarefas:RodarNaApi, a própria API roda a fila e agenda as tarefas repetidas.
    /// </summary>
    [Collection("Api")]
    public class TarefasNaApiTests(ApiFixture api)
    {
        [Fact]
        public async Task ComRodarNaApiAApiAgendaAsTarefasESobeOServidorDaFila()
        {
            await using var noAr = api.WithWebHostBuilder(builder => builder.UseSetting("Tarefas:RodarNaApi", "true"));
            noAr.CreateClient(); //sobe a API

            using var conexao = noAr.Services.GetRequiredService<JobStorage>().GetConnection();
            conexao.GetRecurringJobs().Select(t => t.Id).Should()
                .Contain([RotinaDoFinanceiroTarefa.Id, AvisoEstoqueBaixoTarefa.Id, ResumoSemanalTarefa.Id]);

            noAr.Services.GetServices<IHostedService>().Should().Contain(s => s.GetType().Name.Contains("BackgroundJobServer"));
        }

        [Fact]
        public void SemAOpcaoAApiSoPoeNaFila()
        {
            api.Services.GetServices<IHostedService>().Should().NotContain(s => s.GetType().Name.Contains("BackgroundJobServer"));
        }

        [Fact]
        public async Task AsTarefasNaApiEscolhemAEmpresaEmVezDeLerDoToken()
        {
            await using var tarefas = ServicosDasTarefas.MontarParaRodarNaApi(api.Services, api.ConnectionString);
            using var scope = tarefas.CreateScope();

            scope.ServiceProvider.GetRequiredService<ITenantAtual>().Should().BeOfType<TenantEscolhido>();
            //As tarefas repetidas montam com tudo o que pedem (empresa escolhida, e-mail, fila)
            ActivatorUtilities.CreateInstance<RotinaDoFinanceiroTarefa>(scope.ServiceProvider).Should().NotBeNull();
            ActivatorUtilities.CreateInstance<AvisoEstoqueBaixoTarefa>(scope.ServiceProvider).Should().NotBeNull();
            ActivatorUtilities.CreateInstance<ResumoSemanalTarefa>(scope.ServiceProvider).Should().NotBeNull();
        }
    }
}
