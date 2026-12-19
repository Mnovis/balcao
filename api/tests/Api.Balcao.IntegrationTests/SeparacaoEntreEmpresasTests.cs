using FluentAssertions;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Net;
using System.Net.Http.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// A prova principal do Balcão: duas empresas no mesmo banco, cada uma só com os próprios dados.
    /// </summary>
    [Collection("Api")]
    public class SeparacaoEntreEmpresasTests(ApiFixture api)
    {
        [Fact]
        public async Task EmpresaANaoLeEditaNemApagaClientesDaEmpresaB()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Tijolo");
            var empresaB = await CriarEmpresaELogarAsync(api, "Anilha");
            var idClienteDaB = await CriarClienteAsync(empresaB, new { nome = "Aluno da Anilha" });

            //Não lê: o cliente da B não aparece na lista nem na busca por id da A
            (await NomesDosClientesAsync(empresaA)).Should().NotContain("Aluno da Anilha");
            (await empresaA.GetAsync($"/api/v1/clientes/{idClienteDaB}"))
                .StatusCode.Should().Be(HttpStatusCode.NotFound);

            //Não edita
            (await empresaA.PutAsJsonAsync($"/api/v1/clientes/{idClienteDaB}", new { nome = "Invadido pela Tijolo" }))
                .StatusCode.Should().Be(HttpStatusCode.NotFound);

            //Não apaga
            (await empresaA.DeleteAsync($"/api/v1/clientes/{idClienteDaB}"))
                .StatusCode.Should().Be(HttpStatusCode.NotFound);

            //O cliente da B continua lá, intacto
            (await NomesDosClientesAsync(empresaB)).Should().ContainSingle().Which.Should().Be("Aluno da Anilha");
        }

        [Fact]
        public async Task TenantIdEnviadoPeloFrontEIgnorado()
        {
            var empresaA = await CriarEmpresaELogarAsync(api, "Loja de Material");
            var empresaB = await CriarEmpresaELogarAsync(api, "Imobiliária");

            //A tenta gravar um cliente "na empresa B" mandando um tenantId no corpo
            var idEmpresaB = IdDaEmpresa(empresaB);
            await CriarClienteAsync(empresaA, new { nome = "Cliente infiltrado", tenantId = idEmpresaB });

            (await NomesDosClientesAsync(empresaB)).Should().BeEmpty();
            (await NomesDosClientesAsync(empresaA)).Should().Contain("Cliente infiltrado");
        }

        [Fact]
        public async Task ClientesSemLoginRetorna401()
        {
            var resposta = await api.CreateClient().GetAsync("/api/v1/clientes");

            resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task ClienteInvalidoRetorna400ComMensagens()
        {
            var empresa = await CriarEmpresaELogarAsync(api, "Validação");

            var resposta = await empresa.PostAsJsonAsync("/api/v1/clientes", new { nome = "", email = "email-ruim" });

            resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await resposta.Content.ReadFromJsonAsync<List<string>>()).Should()
                .Contain("Informe o nome do cliente.")
                .And.Contain("Informe um endereço de email válido.");
        }

        //O id da empresa está dentro do token; o teste lê de lá para tentar usá-lo
        private static Guid IdDaEmpresa(HttpClient http)
        {
            var token = new JsonWebToken(http.DefaultRequestHeaders.Authorization!.Parameter!);
            return Guid.Parse(token.GetClaim("tenantId").Value);
        }
    }
}
