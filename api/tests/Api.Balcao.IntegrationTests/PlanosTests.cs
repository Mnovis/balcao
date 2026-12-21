using Api.Balcao.Domain.Entities;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// O plano Grátis deixa 2 módulos, o Pro deixa todos, e o plano de uma empresa não muda nada na outra.
    /// </summary>
    [Collection("Api")]
    public class PlanosTests(ApiFixture api)
    {
        [Fact]
        public async Task ContaNovaComecaNoGratisComOsModulosDesligados()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Plano Novo");

            var assinatura = await dono.GetFromJsonAsync<JsonElement>("/api/v1/assinatura");
            assinatura.GetProperty("plano").GetString().Should().Be("Gratis");
            assinatura.GetProperty("limiteDeModulos").GetInt32().Should().Be(2);

            (await ModulosAsync(dono)).Values.Should().AllSatisfy(m => m.Should().Be("desligado"));
            (await dono.GetAsync("/api/v1/pedidos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await dono.GetAsync("/api/v1/clientes")).StatusCode.Should().Be(HttpStatusCode.OK); //clientes valem sempre
        }

        [Fact]
        public async Task TerceiroModuloNoGratisDa400ETrocarUmPorOutroPode()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Plano Limite");

            (await LigarAsync(dono, "pedidos", true)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await LigarAsync(dono, "agenda", true)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await LigarAsync(dono, "agenda", true)).StatusCode.Should().Be(HttpStatusCode.OK); //o que já está ligado não conta duas vezes

            var terceiro = await LigarAsync(dono, "financeiro", true);
            terceiro.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await terceiro.Content.ReadAsStringAsync()).Should().Contain("O plano Grátis permite 2 módulos. Assine o Pro para ligar mais.");
            (await dono.GetAsync("/api/v1/lancamentos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            (await LigarAsync(dono, "agenda", false)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await LigarAsync(dono, "financeiro", true)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await dono.GetAsync("/api/v1/lancamentos")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task ProVencidoDeixaValerSoOsDoisPrimeirosSemDesligarNada()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Plano Vencido");
            (await dono.GetAsync("/api/v1/recursos")).StatusCode.Should().Be(HttpStatusCode.OK);

            //O período pago acabou ontem
            await MudarValidadeAsync(dono, DateTime.UtcNow.AddDays(-1));

            (await dono.GetFromJsonAsync<JsonElement>("/api/v1/assinatura")).GetProperty("plano").GetString().Should().Be("Gratis");
            (await ModulosAsync(dono)).Should().BeEquivalentTo(new Dictionary<string, string>
            {
                ["Pedidos"] = "ligado",
                ["Estoque"] = "ligado",
                ["Agenda"] = "bloqueado",
                ["Financeiro"] = "bloqueado",
                ["Relatorios"] = "bloqueado",
            });
            (await dono.GetAsync("/api/v1/pedidos")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await dono.GetAsync("/api/v1/recursos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            //Pagou de novo: tudo volta, porque nada foi desligado no banco
            await MudarValidadeAsync(dono, DateTime.UtcNow.AddDays(30));
            (await dono.GetAsync("/api/v1/recursos")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task OProDaEmpresaANaoLiberaNadaNaB()
        {
            await CriarEmpresaELogarAsync(api, "Plano A Pro");
            var donoB = await CriarEmpresaNoGratisAsync(api, "Plano B Gratis");

            await LigarAsync(donoB, "pedidos", true);
            await LigarAsync(donoB, "estoque", true);
            (await LigarAsync(donoB, "agenda", true)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await donoB.GetFromJsonAsync<JsonElement>("/api/v1/assinatura")).GetProperty("plano").GetString().Should().Be("Gratis");
        }

        [Fact]
        public async Task SoODonoVeOPlanoEQuemEstaLogadoNaoCriaOutraConta()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Plano Papeis");
            var (gerente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);

            (await gerente.GetAsync("/api/v1/assinatura")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

            var outraConta = await dono.PostAsJsonAsync("/api/v1/empresas/criar", new
            {
                nomeEmpresa = "Outra",
                segmento = "Teste",
                nome = "Alguém",
                email = $"{Guid.NewGuid():N}@teste.test",
                senha = Senha
            });
            outraConta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        #region Auxiliares

        private static Task<HttpResponseMessage> LigarAsync(HttpClient http, string modulo, bool ativo) =>
            http.PutAsJsonAsync($"/api/v1/modulos/{modulo}", new { ativo });

        //"ligado", "desligado" ou "bloqueado" (ligado pelo Dono, mas fora do limite do plano)
        private static async Task<Dictionary<string, string>> ModulosAsync(HttpClient http) =>
            (await http.GetFromJsonAsync<List<JsonElement>>("/api/v1/modulos"))!.ToDictionary(
                m => m.GetProperty("modulo").GetString()!,
                m => m.GetProperty("ativo").GetBoolean() ? "ligado" : m.GetProperty("bloqueadoPeloPlano").GetBoolean() ? "bloqueado" : "desligado");

        //Muda o fim do período pago direto no banco, como se o tempo tivesse passado
        private async Task MudarValidadeAsync(HttpClient dono, DateTime validaAte)
        {
            var empresaId = Guid.Parse(ClaimDoToken(dono, "tenantId"));
            using var scope = api.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DataContext>().Set<Assinatura>().IgnoreQueryFilters()
                .Where(a => a.TenantId == empresaId).ExecuteUpdateAsync(s => s.SetProperty(a => a.ValidaAte, validaAte));
        }

        #endregion
    }
}
