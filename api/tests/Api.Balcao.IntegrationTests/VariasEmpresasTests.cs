using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// A mesma pessoa em duas empresas, com um papel em cada: escolhe no login, troca depois,
    /// e em cada momento só enxerga os dados da empresa do token.
    /// </summary>
    [Collection("Api")]
    public class VariasEmpresasTests(ApiFixture api)
    {
        [Fact]
        public async Task PessoaEmDuasEmpresasEscolheNoLoginETrocaDepois()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Empresa A Duas");
            var donoB = await CriarEmpresaELogarAsync(api, "Empresa B Duas");
            await CriarClienteAsync(donoA, new { nome = "Cliente só da A" });
            await CriarClienteAsync(donoB, new { nome = "Cliente só da B" });

            //Gerente na A e Atendente na B
            var (gerenteNaA, usuarioId) = await CriarFuncionarioELogarAsync(api, donoA, Perfil.Gerente);
            var email = Claim(gerenteNaA, "email");
            await VincularAsync(usuarioId, IdDaEmpresa(donoB), Perfil.Atendente);

            //Sem escolher: a API devolve a lista e nenhum token
            var escolha = await AutenticarAsync(new { email, senha = Senha });
            escolha.GetProperty("accessToken").ValueKind.Should().Be(JsonValueKind.Null);
            escolha.GetProperty("empresas").EnumerateArray().Select(e => e.GetProperty("empresa").GetString())
                .Should().Equal("Empresa A Duas", "Empresa B Duas");

            //Escolhe a B: token de Atendente da B, que só vê os clientes da B
            var naB = await AutenticarAsync(new { email, senha = Senha, empresaId = IdDaEmpresa(donoB) });
            naB.GetProperty("perfil").GetString().Should().Be(Perfil.Atendente);
            var httpB = ComToken(naB.GetProperty("accessToken").GetString()!);
            (await NomesDosClientesAsync(httpB)).Should().Equal("Cliente só da B");

            //Troca para a A sem senha: token de Gerente da A, que só vê os clientes da A
            var troca = await httpB.PostAsJsonAsync("/api/v1/usuarios/trocar-empresa", new { empresaId = IdDaEmpresa(donoA) });
            troca.StatusCode.Should().Be(HttpStatusCode.OK);
            var naA = await troca.Content.ReadFromJsonAsync<JsonElement>();
            naA.GetProperty("perfil").GetString().Should().Be(Perfil.Gerente);
            (await NomesDosClientesAsync(ComToken(naA.GetProperty("accessToken").GetString()!))).Should().Equal("Cliente só da A");
        }

        [Fact]
        public async Task EntrarOuTrocarParaEmpresaAlheiaENegado()
        {
            var donoA = await CriarEmpresaELogarAsync(api, "Empresa A Alheia");
            var donoB = await CriarEmpresaELogarAsync(api, "Empresa B Alheia");

            (await donoA.PostAsJsonAsync("/api/v1/usuarios/trocar-empresa", new { empresaId = IdDaEmpresa(donoB) }))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);

            var login = await api.CreateClient().PostAsJsonAsync("/api/v1/usuarios/autenticar",
                new { email = Claim(donoA, "email"), senha = Senha, empresaId = IdDaEmpresa(donoB) });
            login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        private async Task<JsonElement> AutenticarAsync(object request)
        {
            var resposta = await api.CreateClient().PostAsJsonAsync("/api/v1/usuarios/autenticar", request);
            resposta.StatusCode.Should().Be(HttpStatusCode.OK);
            return await resposta.Content.ReadFromJsonAsync<JsonElement>();
        }

        private HttpClient ComToken(string token)
        {
            var http = api.CreateClient();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return http;
        }

        private async Task VincularAsync(Guid usuarioId, Guid empresaId, string perfil)
        {
            using var scope = api.Services.CreateScope();
            var perfilId = (await scope.ServiceProvider.GetRequiredService<IPerfilRepository>().ObterPorNomeAsync(perfil))!.Id;
            var banco = scope.ServiceProvider.GetRequiredService<DataContext>();
            banco.Add(new Vinculo { UsuarioId = usuarioId, EmpresaId = empresaId, PerfilId = perfilId });
            await banco.SaveChangesAsync();
        }

        private static string Claim(HttpClient http, string nome) =>
            new JsonWebToken(http.DefaultRequestHeaders.Authorization!.Parameter!).GetClaim(nome).Value;

        private static Guid IdDaEmpresa(HttpClient http) => Guid.Parse(Claim(http, "tenantId"));
    }
}
