using Api.Balcao.Domain.Entities;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// A demonstração volta aos exemplos quando eles têm mais de 20 horas, apagando o que visitantes criaram.
    /// Cada teste usa um banco só dele: apagar tudo no banco dos outros testes atrapalharia todos.
    /// </summary>
    [Collection("Api")]
    public class DemoTests(ApiFixture api)
    {
        private const string SenhaDosExemplos = "Balcao@2026";

        [Fact]
        public async Task ComDemoAtivaOBancoVazioGanhaOsExemplos()
        {
            var banco = await CriarBancoAsync();

            await using var demo = Subir(banco, demoAtiva: true);

            (await NomesDasEmpresasAsync(demo)).Should().BeEquivalentTo("Tijolo", "Anilha", "Prumo Materiais de Construção", "Chave Certa Imóveis");
        }

        [Fact]
        public async Task ExemplosNovosFicamEVelhosVoltamAoInicioSemOQueOVisitanteCriou()
        {
            var banco = await CriarBancoAsync();
            await using (var primeira = Subir(banco, demoAtiva: true))
            {
                await CriarEmpresaNoGratisAsync(primeira, "Empresa do Visitante");
            }

            //Subiu de novo logo depois: os exemplos são novos, nada muda
            await using (var logoDepois = Subir(banco, demoAtiva: true))
            {
                (await NomesDasEmpresasAsync(logoDepois)).Should().Contain(n => n.StartsWith("Empresa do Visitante"));
                await EnvelhecerAsync(logoDepois, TimeSpan.FromHours(21));
            }

            //Subiu no dia seguinte: tudo volta aos exemplos
            await using var noDiaSeguinte = Subir(banco, demoAtiva: true);
            (await NomesDasEmpresasAsync(noDiaSeguinte)).Should().HaveCount(4).And.NotContain(n => n.StartsWith("Empresa do Visitante"));

            //Os papéis (tabela PERFIS) continuam lá: o Dono de exemplo entra normalmente
            var dono = await LogarAsync(noDiaSeguinte, "dono@tijolo.test", SenhaDosExemplos);
            (await dono.GetAsync("/api/v1/clientes")).EnsureSuccessStatusCode();
        }

        [Fact]
        public async Task SemDemoAtivaNadaEApagado()
        {
            var banco = await CriarBancoAsync();
            await using (var primeira = Subir(banco, demoAtiva: true))
            {
                await CriarEmpresaNoGratisAsync(primeira, "Empresa do Visitante");
                await EnvelhecerAsync(primeira, TimeSpan.FromDays(3));
            }

            await using var semDemo = Subir(banco, demoAtiva: false);

            (await NomesDasEmpresasAsync(semDemo)).Should().HaveCount(5).And.Contain(n => n.StartsWith("Empresa do Visitante"));
        }

        #region Auxiliares

        //Um banco novo no mesmo PostgreSQL dos testes
        private async Task<string> CriarBancoAsync()
        {
            var nome = $"demo_{Guid.NewGuid():N}";
            await using (var conexao = new NpgsqlConnection(api.ConnectionString))
            {
                await conexao.OpenAsync();
                await using var comando = new NpgsqlCommand($"CREATE DATABASE \"{nome}\"", conexao);
                await comando.ExecuteNonQueryAsync();
            }
            return new NpgsqlConnectionStringBuilder(api.ConnectionString) { Database = nome }.ConnectionString;
        }

        //Sobe a API nesse banco, como no ar: aplica as migrations e, com a demo ativa, renova os exemplos
        private WebApplicationFactory<Program> Subir(string banco, bool demoAtiva)
        {
            var host = api.WithWebHostBuilder(builder => builder
                .UseSetting("ConnectionStrings:DefaultConnection", banco)
                .UseSetting("Banco:AplicarMigrationsAoIniciar", "true")
                .UseSetting("Banco:SenhaDosExemplos", SenhaDosExemplos)
                .UseSetting("Demo:Ativa", demoAtiva.ToString()));
            host.CreateClient(); //a subida roda aqui
            return host;
        }

        private static async Task<List<string>> NomesDasEmpresasAsync(WebApplicationFactory<Program> host)
        {
            using var scope = host.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<DataContext>().Set<Empresa>().Select(e => e.Nome).ToListAsync();
        }

        //Como se o tempo tivesse passado: todas as empresas ficam mais velhas
        private static async Task EnvelhecerAsync(WebApplicationFactory<Program> host, TimeSpan quanto)
        {
            using var scope = host.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DataContext>().Set<Empresa>()
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.DataCadastro, e => e.DataCadastro - quanto));
        }

        #endregion
    }
}
