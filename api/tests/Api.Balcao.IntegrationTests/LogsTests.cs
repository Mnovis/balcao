using FluentAssertions;
using Serilog.Events;
using System.Net;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// Cada requisição vira uma linha de log com a rota e a empresa, sem token nem senha.
    /// </summary>
    [Collection("Api")]
    public class LogsTests(ApiFixture api)
    {
        [Fact]
        public async Task RequisicaoRegistraARotaEAEmpresaDoToken()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Logs Empresa");
            var empresaId = ClaimDoToken(dono, "tenantId");

            (await dono.GetAsync("/api/v1/clientes")).StatusCode.Should().Be(HttpStatusCode.OK);

            var linha = await EsperarAsync(e => Texto(e, "Rota") == "/api/v1/clientes" && Texto(e, "TenantId") == empresaId);
            Texto(linha, "StatusCode").Should().Be("200");
            Texto(linha, "RequestMethod").Should().Be("GET");
        }

        [Fact]
        public async Task TokenDoLinkEDoLoginNaoVaoParaOLog()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Logs Segredo");
            var tokenDoLogin = dono.DefaultRequestHeaders.Authorization!.Parameter!;
            var tokenDoConvite = $"token-secreto-{Guid.NewGuid():N}";

            await api.CreateClient().GetAsync($"/api/v1/convites/{tokenDoConvite}");
            await EsperarAsync(e => Texto(e, "Rota") == "/api/v1/convites/{token}");

            //Nenhum evento, em nenhum campo, tem o token do link, o JWT ou a senha
            foreach (var evento in api.Logs.Eventos)
            {
                var tudo = evento.RenderMessage() + string.Join("|", evento.Properties.Values);
                tudo.Should().NotContain(tokenDoConvite).And.NotContain(tokenDoLogin).And.NotContain(Senha);
            }
        }

        //A linha da requisição é escrita logo depois da resposta: espera ela aparecer
        private async Task<LogEvent> EsperarAsync(Func<LogEvent, bool> procura)
        {
            for (var tentativa = 0; tentativa < 40; tentativa++)
            {
                var achado = api.Logs.Eventos.FirstOrDefault(procura);
                if (achado is not null) return achado;
                await Task.Delay(50);
            }
            throw new Xunit.Sdk.XunitException("A linha de log esperada não apareceu.");
        }

        private static string? Texto(LogEvent evento, string campo) =>
            evento.Properties.TryGetValue(campo, out var valor) ? (valor as ScalarValue)?.Value?.ToString() : null;
    }
}
