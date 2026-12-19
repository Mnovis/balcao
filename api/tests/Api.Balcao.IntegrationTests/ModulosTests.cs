using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Api.Balcao.IntegrationTests
{
    [Collection("Api")]
    public class ModulosTests(ApiFixture api)
    {
        private const string RotaDoModuloPedidos = "/api/v1/teste/pedidos";

        [Fact]
        public async Task ContaNovaNasceComPedidosEEstoqueLigados()
        {
            var empresa = await ApiCliente.CriarEmpresaELogarAsync(api, "Empresa Módulos Novos");

            var modulos = await ModulosAsync(empresa);

            modulos.Should().BeEquivalentTo(new Dictionary<string, bool> { ["Pedidos"] = true, ["Estoque"] = true });
            (await empresa.GetAsync(RotaDoModuloPedidos)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task ModuloDesligadoRetorna403EVoltaAoLigar()
        {
            var empresa = await ApiCliente.CriarEmpresaELogarAsync(api, "Empresa Desliga Pedidos");

            (await empresa.PutAsJsonAsync("/api/v1/modulos/pedidos", new { ativo = false })).StatusCode.Should().Be(HttpStatusCode.OK);

            var bloqueada = await empresa.GetAsync(RotaDoModuloPedidos);
            bloqueada.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await bloqueada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()
                .Should().Be("O módulo Pedidos está desligado para esta empresa.");
            (await ModulosAsync(empresa))["Pedidos"].Should().BeFalse();

            (await empresa.PutAsJsonAsync("/api/v1/modulos/pedidos", new { ativo = true })).StatusCode.Should().Be(HttpStatusCode.OK);
            (await empresa.GetAsync(RotaDoModuloPedidos)).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task DesligarModuloNaoAfetaOutraEmpresa()
        {
            var empresaA = await ApiCliente.CriarEmpresaELogarAsync(api, "Empresa A Módulos");
            var empresaB = await ApiCliente.CriarEmpresaELogarAsync(api, "Empresa B Módulos");

            (await empresaA.PutAsJsonAsync("/api/v1/modulos/pedidos", new { ativo = false })).EnsureSuccessStatusCode();

            (await empresaB.GetAsync(RotaDoModuloPedidos)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await ModulosAsync(empresaB))["Pedidos"].Should().BeTrue();
        }

        [Theory]
        [InlineData(Perfil.Gerente)]
        [InlineData(Perfil.Atendente)]
        public async Task SoODonoLigaEDesligaModulos(string perfil)
        {
            //Convites chegam na etapa 3; até lá, o token de Gerente ou Atendente é gerado direto
            var (token, _) = api.Services.GetRequiredService<JwtTokenHelper>()
                .GerarToken(Guid.NewGuid(), "funcionario@teste.test", Guid.NewGuid(), perfil);
            var funcionario = api.CreateClient();
            funcionario.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            (await funcionario.PutAsJsonAsync("/api/v1/modulos/pedidos", new { ativo = false })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await funcionario.GetAsync("/api/v1/modulos")).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task ModuloInexistenteRetorna404ESemAtivoRetorna400()
        {
            var empresa = await ApiCliente.CriarEmpresaELogarAsync(api, "Empresa Módulo Errado");

            (await empresa.PutAsJsonAsync("/api/v1/modulos/agenda", new { ativo = false })).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresa.PutAsJsonAsync("/api/v1/modulos/99", new { ativo = false })).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await empresa.PutAsJsonAsync("/api/v1/modulos/pedidos", new { })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        private static async Task<Dictionary<string, bool>> ModulosAsync(HttpClient http)
        {
            var modulos = await http.GetFromJsonAsync<List<JsonElement>>("/api/v1/modulos");
            return modulos!.ToDictionary(m => m.GetProperty("modulo").GetString()!, m => m.GetProperty("ativo").GetBoolean());
        }
    }
}
