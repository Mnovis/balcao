using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    [Collection("Api")]
    public class ContaEAutenticacaoTests(ApiFixture api)
    {
        [Fact]
        public async Task CriarContaComEmailRepetidoRetorna409()
        {
            var http = api.CreateClient();
            var conta = new { nomeEmpresa = "Repetida", segmento = "Teste", nome = "Dono Repetido", email = $"{Guid.NewGuid():N}@teste.test", senha = Senha };

            (await http.PostAsJsonAsync("/api/v1/empresas/criar", conta)).StatusCode.Should().Be(HttpStatusCode.Created);
            (await http.PostAsJsonAsync("/api/v1/empresas/criar", conta)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        }

        [Fact]
        public async Task AutenticarComSenhaErradaRetorna401()
        {
            var http = api.CreateClient();
            var email = $"{Guid.NewGuid():N}@teste.test";
            await http.PostAsJsonAsync("/api/v1/empresas/criar", new { nomeEmpresa = "Senha Errada", segmento = "Teste", nome = "Dono Teste", email, senha = Senha });

            var resposta = await http.PostAsJsonAsync("/api/v1/usuarios/autenticar", new { email, senha = "Senha@999" });

            resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }
}
