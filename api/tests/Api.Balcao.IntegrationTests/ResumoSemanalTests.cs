using Api.Balcao.Application.Tarefas;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using FluentAssertions;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// O resumo de domingo, rodando com os mesmos serviços que o worker registra.
    /// </summary>
    [Collection("Api")]
    public class ResumoSemanalTests(ApiFixture api)
    {
        [Fact]
        public async Task DonoEGerenteRecebemOsNumerosDoPainelSoDaPropriaEmpresa()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Resumo A");
            var (gerenteA, _) = await CriarFuncionarioELogarAsync(api, donoA, Perfil.Gerente);
            var (atendenteA, _) = await CriarFuncionarioELogarAsync(api, donoA, Perfil.Atendente);
            await CriarClienteAsync(donoA, new { nome = "Cliente da A" });
            var receita = (await (await donoA.PostAsJsonAsync("/api/v1/lancamentos",
                new { tipo = "Receita", descricao = "Venda", categoria = "Venda", valor = 321.45m, vencimento = "2025-01-10" }))
                .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            await donoA.PatchAsync($"/api/v1/lancamentos/pagar/{receita}", null);
            await donoA.PostAsJsonAsync("/api/v1/lancamentos",
                new { tipo = "Receita", descricao = "Fiado", categoria = "Venda", valor = 50m, vencimento = "2025-01-10" }); //vencida

            var donoB = await CriarEmpresaELogarAsync(api, "Resumo B");
            (await donoB.PutAsJsonAsync("/api/v1/modulos/relatorios", new { ativo = false })).EnsureSuccessStatusCode();

            var caixa = await RodarTarefaAsync();

            var deA = caixa.Para(ClaimDoToken(donoA, "email"));
            deA.Should().ContainSingle();
            deA[0].Assunto.Should().StartWith("Resumo da semana na Resumo A: ");
            deA[0].Texto.Should().Contain("- Faturamento: R$ 321,45")
                .And.Contain("- Clientes novos: 1 (semana anterior: 0)")
                .And.Contain("- Contas a receber vencidas: R$ 50,00");

            //Os mesmos números que o painel dos últimos 7 dias mostra
            var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Sao_Paulo"));
            var painel = await donoA.GetFromJsonAsync<JsonElement>($"/api/v1/relatorios/painel?de={hoje.AddDays(-6):yyyy-MM-dd}&ate={hoje:yyyy-MM-dd}");
            painel.GetProperty("faturamento").GetProperty("total").GetDecimal().Should().Be(321.45m);

            caixa.Para(ClaimDoToken(gerenteA, "email")).Should().ContainSingle();
            caixa.Para(ClaimDoToken(atendenteA, "email")).Should().BeEmpty(); //Atendente não vê relatórios
            caixa.Para(ClaimDoToken(donoB, "email")).Should().BeEmpty(); //Relatórios desligado na B
        }

        private async Task<CaixaDeEmailFalsa> RodarTarefaAsync()
        {
            var caixa = new CaixaDeEmailFalsa();

            var services = new ServiceCollection()
                .AdicionarServicosDasTarefas(api.ConnectionString)
                .AddSingleton<IEmailService>(caixa)
                .AddSingleton<IBackgroundJobClient, FilaNaHora>();

            await using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            await ActivatorUtilities.CreateInstance<ResumoSemanalTarefa>(scope.ServiceProvider).ExecutarAsync();

            return caixa;
        }
    }
}
