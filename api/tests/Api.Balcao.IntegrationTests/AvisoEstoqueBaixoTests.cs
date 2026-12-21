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
    /// A tarefa diária do worker, rodando com os mesmos serviços que o worker registra
    /// (sem login: ela escolhe a empresa de cada escopo).
    /// </summary>
    [Collection("Api")]
    public class AvisoEstoqueBaixoTests(ApiFixture api)
    {
        [Fact]
        public async Task SoODonoDeQuemTemEstoqueBaixoRecebeESoComOsProdutosDaEmpresa()
        {
            //A: um produto baixo, um com folga e um que não controla estoque
            var donoA = await CriarEmpresaELogarAsync(api, "Prumo Aviso A");
            await ProdutoAsync(donoA, "Cimento da A", saldo: 2, minimo: 5);
            await ProdutoAsync(donoA, "Areia da A", saldo: 10, minimo: 5);
            await ProdutoAsync(donoA, "Frete da A", saldo: 0, minimo: 0, controlaEstoque: false);
            var (gerenteA, _) = await CriarFuncionarioELogarAsync(api, donoA, Perfil.Gerente);

            //B: produto baixo, mas o módulo Estoque está desligado
            var donoB = await CriarEmpresaELogarAsync(api, "Prumo Aviso B");
            await ProdutoAsync(donoB, "Tijolo da B", saldo: 1, minimo: 5);
            (await donoB.PutAsJsonAsync("/api/v1/modulos/estoque", new { ativo = false })).EnsureSuccessStatusCode();

            //C: tudo com folga
            var donoC = await CriarEmpresaELogarAsync(api, "Prumo Aviso C");
            await ProdutoAsync(donoC, "Cal da C", saldo: 8, minimo: 3);

            var caixa = await RodarTarefaAsync();

            var emailsA = caixa.Para(ClaimDoToken(donoA, "email"));
            emailsA.Should().ContainSingle();
            emailsA[0].Assunto.Should().Be("Estoque baixo na Prumo Aviso A: 1 produto");
            emailsA[0].Texto.Should().Contain("Cimento da A: saldo 2 un (mínimo 5)")
                .And.NotContain("Areia da A").And.NotContain("Frete da A")
                .And.NotContain("da B").And.NotContain("da C");

            caixa.Para(ClaimDoToken(gerenteA, "email")).Should().BeEmpty(); //o aviso vai só para o Dono
            caixa.Para(ClaimDoToken(donoB, "email")).Should().BeEmpty();
            caixa.Para(ClaimDoToken(donoC, "email")).Should().BeEmpty();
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
            await ActivatorUtilities.CreateInstance<AvisoEstoqueBaixoTarefa>(scope.ServiceProvider).ExecutarAsync();

            return caixa;
        }

        private static async Task ProdutoAsync(HttpClient http, string nome, decimal saldo, decimal minimo, bool controlaEstoque = true)
        {
            var resposta = await http.PostAsJsonAsync("/api/v1/produtos",
                new { nome, preco = 10m, unidade = "un", estoqueMinimo = minimo, controlaEstoque });
            resposta.EnsureSuccessStatusCode();
            var id = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

            if (saldo > 0)
            {
                (await http.PostAsJsonAsync($"/api/v1/produtos/{id}/movimentos", new { tipo = "Entrada", quantidade = saldo }))
                    .EnsureSuccessStatusCode();
            }
        }
    }
}
