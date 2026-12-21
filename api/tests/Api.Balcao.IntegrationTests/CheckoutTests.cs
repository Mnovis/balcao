using Api.Balcao.Domain.Entities;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// O Dono abre a página de pagamento do Stripe; o resto da equipe não. Stripe falso (ApiFixture.Stripe).
    /// </summary>
    [Collection("Api")]
    public class CheckoutTests(ApiFixture api)
    {
        [Fact]
        public async Task DonoNoGratisRecebeACheckoutComAEmpresaEOEmailDele()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Checkout Gratis");
            var empresaId = Guid.Parse(ClaimDoToken(dono, "tenantId"));

            var resposta = await dono.PostAsync("/api/v1/assinatura/checkout", null);

            resposta.StatusCode.Should().Be(HttpStatusCode.OK);
            (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()
                .Should().Be($"https://checkout.stripe.test/{empresaId}");
            api.Stripe.Checkouts.Should().ContainSingle(c => c.EmpresaId == empresaId)
                .Which.Email.Should().Be(ClaimDoToken(dono, "email"));
        }

        [Fact]
        public async Task GerenteEAtendenteNaoAssinamNemAbremOPortal()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Checkout Papeis");
            var (gerente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Gerente);
            var (atendente, _) = await CriarFuncionarioELogarAsync(api, dono, Perfil.Atendente);

            foreach (var http in new[] { gerente, atendente })
            {
                (await http.PostAsync("/api/v1/assinatura/checkout", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
                (await http.PostAsync("/api/v1/assinatura/portal", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }
        }

        [Fact]
        public async Task QuemJaEstaNoProNaoPagaDuasVezesESemStripeNaoHaPortal()
        {
            var dono = await CriarEmpresaELogarAsync(api, "Checkout Pro"); //Pro de cortesia, sem cliente no Stripe

            var checkout = await dono.PostAsync("/api/v1/assinatura/checkout", null);
            checkout.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await checkout.Content.ReadAsStringAsync()).Should().Contain("já está no Pro");

            var portal = await dono.PostAsync("/api/v1/assinatura/portal", null);
            portal.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await portal.Content.ReadAsStringAsync()).Should().Contain("ainda não tem assinatura no Stripe");
        }

        [Fact]
        public async Task SemAChaveDoStripeResponde503()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Checkout Sem Chave");

            api.Stripe.Configurado = false;
            try
            {
                var resposta = await dono.PostAsync("/api/v1/assinatura/checkout", null);
                resposta.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
                (await resposta.Content.ReadAsStringAsync()).Should().Contain("falta a chave do Stripe");
            }
            finally
            {
                api.Stripe.Configurado = true;
            }
        }
    }
}
