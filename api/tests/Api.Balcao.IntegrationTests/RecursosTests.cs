using Api.Balcao.Domain.Entities;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    [Collection("Api")]
    public class RecursosTests(ApiFixture api)
    {
        [Fact]
        public async Task DonoCadastraEditaEDesativaRecurso()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Anilha Recursos");

            var criado = await dono.PostAsJsonAsync("/api/v1/recursos", new { nome = " Prof. Marcos ", tipo = "profissional" });
            criado.StatusCode.Should().Be(HttpStatusCode.Created);
            var recurso = await criado.Content.ReadFromJsonAsync<JsonElement>();
            recurso.GetProperty("nome").GetString().Should().Be("Prof. Marcos");
            recurso.GetProperty("tipo").GetString().Should().Be("Profissional");
            var id = recurso.GetProperty("id").GetGuid();

            (await dono.PutAsJsonAsync($"/api/v1/recursos/{id}", new { nome = "Sala de avaliação", tipo = "Sala" })).EnsureSuccessStatusCode();
            var desativado = await (await dono.PatchAsync($"/api/v1/recursos/desativar/{id}", null)).Content.ReadFromJsonAsync<JsonElement>();
            desativado.GetProperty("ativo").GetBoolean().Should().BeFalse();

            var lista = await dono.GetFromJsonAsync<List<JsonElement>>("/api/v1/recursos");
            lista.Should().ContainSingle().Which.GetProperty("tipo").GetString().Should().Be("Sala");
        }

        [Fact]
        public async Task NomeRepetidoNaMesmaEmpresaETipoInvalidoSaoRecusados()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Anilha Nome Repetido");
            var outra = await CriarEmpresaELogarAsync(api, "Outra Nome Repetido");

            (await dono.PostAsJsonAsync("/api/v1/recursos", new { nome = "Sala 1", tipo = "Sala" })).EnsureSuccessStatusCode();
            (await dono.PostAsJsonAsync("/api/v1/recursos", new { nome = "Sala 1", tipo = "Sala" })).StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await outra.PostAsJsonAsync("/api/v1/recursos", new { nome = "Sala 1", tipo = "Sala" })).StatusCode.Should().Be(HttpStatusCode.Created);

            var invalido = await dono.PostAsJsonAsync("/api/v1/recursos", new { nome = "", tipo = "Carro" });
            invalido.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await invalido.Content.ReadFromJsonAsync<List<string>>()).Should().HaveCount(2);
        }

        [Fact]
        public async Task AtendenteSoConsultaEAgendaDesligadaBloqueia()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Anilha Papeis Recursos");
            var (atendente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);
            var (gerente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);

            (await atendente.PostAsJsonAsync("/api/v1/recursos", new { nome = "Sala A", tipo = "Sala" })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await gerente.PostAsJsonAsync("/api/v1/recursos", new { nome = "Sala G", tipo = "Sala" })).StatusCode.Should().Be(HttpStatusCode.Created);
            (await atendente.GetFromJsonAsync<List<JsonElement>>("/api/v1/recursos")).Should().ContainSingle();

            (await dono.PutAsJsonAsync("/api/v1/modulos/agenda", new { ativo = false })).EnsureSuccessStatusCode();
            (await dono.GetAsync("/api/v1/recursos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task EmpresaANaoVeNemEditaRecursosDaB()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Anilha Recursos A");
            var empresaB = await CriarEmpresaELogarAsync(api, "Chave Recursos B");

            var recursoB = await (await empresaB.PostAsJsonAsync("/api/v1/recursos", new { nome = "Casa Recreio", tipo = "Imovel" }))
                .Content.ReadFromJsonAsync<JsonElement>();
            var idB = recursoB.GetProperty("id").GetGuid();

            (await empresaA.GetFromJsonAsync<List<JsonElement>>("/api/v1/recursos")).Should().BeEmpty();
            (await empresaA.GetAsync($"/api/v1/recursos/{idB}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PutAsJsonAsync($"/api/v1/recursos/{idB}", new { nome = "Invadido", tipo = "Sala" })).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresaA.PatchAsync($"/api/v1/recursos/desativar/{idB}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);

            var intacto = await empresaB.GetFromJsonAsync<JsonElement>($"/api/v1/recursos/{idB}");
            intacto.GetProperty("nome").GetString().Should().Be("Casa Recreio");
            intacto.GetProperty("ativo").GetBoolean().Should().BeTrue();
        }
    }
}
