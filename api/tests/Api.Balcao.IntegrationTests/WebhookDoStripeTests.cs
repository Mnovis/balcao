using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Models;
using Api.Balcao.Infrastructure.Contexts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using static Api.Balcao.IntegrationTests.ApiCliente;

namespace Api.Balcao.IntegrationTests
{
    /// <summary>
    /// O webhook do Stripe: os avisos são montados como o Stripe manda e assinados aqui com o segredo de teste.
    /// O "estado atual no Stripe", que a API busca, fica em api.Stripe.Assinaturas.
    /// </summary>
    [Collection("Api")]
    public class WebhookDoStripeTests(ApiFixture api)
    {
        [Fact]
        public async Task AvisoComAssinaturaErradaOuAntigaDa400ENaoMudaNada()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Webhook Falso");
            var (assinaturaId, corpo) = Checkout(dono, "active");

            //Alguém tentando liberar o Pro de graça, sem o segredo
            (await EnviarAsync(corpo, Assinar(corpo, "whsec_segredo_errado"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            //O aviso verdadeiro, mas guardado e reenviado 10 minutos depois (ataque de repetição)
            (await EnviarAsync(corpo, Assinar(corpo, StripeFalso.SegredoDoWebhook, DateTimeOffset.UtcNow.AddMinutes(-10))))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await EnviarAsync(corpo, "")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            (await PlanoAsync(dono)).Should().Be("Gratis");
        }

        [Fact]
        public async Task CheckoutPagoLigaOProEOMesmoAvisoDuasVezesGravaUmaVez()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Webhook Pago");
            var (assinaturaId, corpo) = Checkout(dono, "active");

            (await EnviarAsync(corpo)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await EnviarAsync(corpo)).StatusCode.Should().Be(HttpStatusCode.OK); //o Stripe reenviou

            var assinatura = await dono.GetFromJsonAsync<JsonElement>("/api/v1/assinatura");
            assinatura.GetProperty("plano").GetString().Should().Be("Pro");
            assinatura.GetProperty("status").GetString().Should().Be("Ativa");
            assinatura.GetProperty("temAssinaturaNoStripe").GetBoolean().Should().BeTrue();

            using var scope = api.Services.CreateScope();
            var dataContext = scope.ServiceProvider.GetRequiredService<DataContext>();
            (await dataContext.Set<Assinatura>().IgnoreQueryFilters().CountAsync(a => a.StripeSubscriptionId == assinaturaId)).Should().Be(1);
            (await dataContext.Set<AvisoDoStripe>().CountAsync(a => a.Id == IdDoAviso(corpo))).Should().Be(1);

            //No Pro, o terceiro módulo liga
            foreach (var modulo in new[] { "pedidos", "estoque", "agenda" })
                (await dono.PutAsJsonAsync($"/api/v1/modulos/{modulo}", new { ativo = true })).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task CancelamentoVoltaAoGratisEBloqueiaOTerceiroModulo()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Webhook Cancela");
            var (assinaturaId, corpo) = Checkout(dono, "active");
            await EnviarAsync(corpo);
            foreach (var modulo in new[] { "pedidos", "estoque", "agenda" })
                await dono.PutAsJsonAsync($"/api/v1/modulos/{modulo}", new { ativo = true });

            //O Dono cancelou no portal do Stripe
            MudarNoStripe(assinaturaId, "canceled");
            (await EnviarAsync(AvisoDaAssinatura("customer.subscription.deleted", assinaturaId, "canceled", dono))).StatusCode.Should().Be(HttpStatusCode.OK);

            (await PlanoAsync(dono)).Should().Be("Gratis");
            var agenda = (await dono.GetFromJsonAsync<List<JsonElement>>("/api/v1/modulos"))!.Single(m => m.GetProperty("modulo").GetString() == "Agenda");
            agenda.GetProperty("bloqueadoPeloPlano").GetBoolean().Should().BeTrue();
            (await dono.GetAsync("/api/v1/recursos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await dono.GetAsync("/api/v1/pedidos")).StatusCode.Should().Be(HttpStatusCode.OK); //os 2 primeiros continuam
        }

        [Fact]
        public async Task AvisoAtrasadoNaoDesfazOQueOStripeDizAgora()
        {
            var dono = await CriarEmpresaNoGratisAsync(api, "Webhook Fora De Ordem");
            var (assinaturaId, corpo) = Checkout(dono, "active");
            await EnviarAsync(corpo);

            //Um aviso antigo ("estava incompleta") chega depois; no Stripe, hoje, ela está ativa
            (await EnviarAsync(AvisoDaAssinatura("customer.subscription.updated", assinaturaId, "incomplete", dono))).StatusCode.Should().Be(HttpStatusCode.OK);

            (await PlanoAsync(dono)).Should().Be("Pro");
        }

        [Fact]
        public async Task AvisoDeUmaEmpresaNaoMexeNaOutraEDesconhecidoEIgnorado()
        {
            var donoA = await CriarEmpresaNoGratisAsync(api, "Webhook A");
            var donoB = await CriarEmpresaNoGratisAsync(api, "Webhook B");

            await EnviarAsync(Checkout(donoA, "active").Corpo);
            (await PlanoAsync(donoA)).Should().Be("Pro");
            (await PlanoAsync(donoB)).Should().Be("Gratis");

            //Assinatura que não existe no Stripe e aviso de outro tipo: 200, e nada muda
            (await EnviarAsync(AvisoDaAssinatura("customer.subscription.updated", "sub_nao_existe", "active", donoB))).StatusCode.Should().Be(HttpStatusCode.OK);
            var outroTipo = Evento("invoice.paid", """{"id":"in_1","object":"invoice"}""");
            (await EnviarAsync(outroTipo)).StatusCode.Should().Be(HttpStatusCode.OK);
            (await PlanoAsync(donoB)).Should().Be("Gratis");
        }

        #region Montar e assinar avisos como o Stripe

        //O checkout pago: a sessão traz a empresa (client_reference_id), o cliente e a assinatura criada
        private (string AssinaturaId, string Corpo) Checkout(HttpClient dono, string status)
        {
            var empresaId = Guid.Parse(ClaimDoToken(dono, "tenantId"));
            var assinaturaId = $"sub_{Guid.NewGuid():N}";
            var clienteId = $"cus_{Guid.NewGuid():N}";
            api.Stripe.Assinaturas[assinaturaId] = new AssinaturaNoStripe(assinaturaId, clienteId, status, DateTime.UtcNow.AddDays(30), empresaId);

            var sessao = JsonSerializer.Serialize(new
            {
                id = $"cs_test_{Guid.NewGuid():N}",
                @object = "checkout.session",
                client_reference_id = empresaId.ToString(),
                customer = clienteId,
                subscription = assinaturaId,
                mode = "subscription"
            });
            return (assinaturaId, Evento("checkout.session.completed", sessao));
        }

        private static string AvisoDaAssinatura(string tipo, string assinaturaId, string status, HttpClient dono)
        {
            var assinatura = JsonSerializer.Serialize(new
            {
                id = assinaturaId,
                @object = "subscription",
                customer = "cus_qualquer",
                status,
                metadata = new { empresaId = ClaimDoToken(dono, "tenantId") },
                items = new { @object = "list", data = Array.Empty<object>() }
            });
            return Evento(tipo, assinatura);
        }

        private static string Evento(string tipo, string objeto) =>
            $"{{\"id\":\"evt_{Guid.NewGuid():N}\",\"object\":\"event\",\"api_version\":\"2025-01-01\",\"created\":{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}," +
            $"\"livemode\":false,\"type\":\"{tipo}\",\"data\":{{\"object\":{objeto}}}}}";

        private void MudarNoStripe(string assinaturaId, string status) =>
            api.Stripe.Assinaturas[assinaturaId] = api.Stripe.Assinaturas[assinaturaId] with { Status = status };

        //Cabeçalho Stripe-Signature: t=momento,v1=HMAC-SHA256 de "momento.corpo" com o segredo do webhook
        private static string Assinar(string corpo, string segredo, DateTimeOffset? quando = null)
        {
            var momento = (quando ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
            var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(segredo), Encoding.UTF8.GetBytes($"{momento}.{corpo}"));
            return $"t={momento},v1={Convert.ToHexStringLower(hash)}";
        }

        private Task<HttpResponseMessage> EnviarAsync(string corpo, string? assinatura = null)
        {
            var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/stripe/webhook")
            {
                Content = new StringContent(corpo, Encoding.UTF8, "application/json")
            };
            requisicao.Headers.Add("Stripe-Signature", assinatura ?? Assinar(corpo, StripeFalso.SegredoDoWebhook));
            return api.CreateClient().SendAsync(requisicao);
        }

        private static string IdDoAviso(string corpo) => JsonDocument.Parse(corpo).RootElement.GetProperty("id").GetString()!;

        private static async Task<string> PlanoAsync(HttpClient dono) =>
            (await dono.GetFromJsonAsync<JsonElement>("/api/v1/assinatura")).GetProperty("plano").GetString()!;

        #endregion
    }
}
