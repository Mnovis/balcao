using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Models;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;

namespace Api.Balcao.Infrastructure.Pagamentos
{
    /// <summary>
    /// O Stripe de verdade (em modo de teste). A chave e o segredo do webhook vêm da configuração
    /// (Stripe:ChaveSecreta e Stripe:SegredoDoWebhook), nunca do código.
    /// </summary>
    public class StripePagamentos(IConfiguration configuration) : IPagamentos
    {
        //R$ 49,00 por mês, em centavos. O preço é criado na hora do checkout: nada a cadastrar no painel do Stripe.
        public const long PrecoDoProEmCentavos = 4900;

        private readonly string? _chave = configuration["Stripe:ChaveSecreta"];
        private readonly string? _segredoDoWebhook = configuration["Stripe:SegredoDoWebhook"];

        public bool Configurado => !string.IsNullOrWhiteSpace(_chave);

        private StripeClient Cliente => new(_chave);

        public async Task<string> CriarCheckoutAsync(Guid empresaId, string? clienteId, string email, string urlDeSucesso, string urlDeCancelamento)
        {
            var opcoes = new SessionCreateOptions
            {
                Mode = "subscription",
                ClientReferenceId = empresaId.ToString(), //volta no aviso de pagamento: é assim que a API sabe qual empresa pagou
                Customer = clienteId,
                CustomerEmail = clienteId is null ? email : null,
                LineItems =
                [
                    new SessionLineItemOptions
                    {
                        Quantity = 1,
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "brl",
                            UnitAmount = PrecoDoProEmCentavos,
                            Recurring = new SessionLineItemPriceDataRecurringOptions { Interval = "month" },
                            ProductData = new SessionLineItemPriceDataProductDataOptions { Name = "Balcão Pro" }
                        }
                    }
                ],
                //A assinatura também leva a empresa: os avisos dela chegam com esse dado, mesmo fora de ordem
                SubscriptionData = new SessionSubscriptionDataOptions
                {
                    Metadata = new Dictionary<string, string> { ["empresaId"] = empresaId.ToString() }
                },
                SuccessUrl = urlDeSucesso,
                CancelUrl = urlDeCancelamento
            };

            var sessao = await new SessionService(Cliente).CreateAsync(opcoes);
            return sessao.Url;
        }

        public async Task<string> CriarPortalAsync(string clienteId, string urlDeVolta)
        {
            var sessao = await new Stripe.BillingPortal.SessionService(Cliente)
                .CreateAsync(new Stripe.BillingPortal.SessionCreateOptions { Customer = clienteId, ReturnUrl = urlDeVolta });
            return sessao.Url;
        }

        public async Task<AssinaturaNoStripe?> ObterAssinaturaAsync(string assinaturaId)
        {
            try
            {
                var assinatura = await new SubscriptionService(Cliente).GetAsync(assinaturaId);
                return Converter(assinatura);
            }
            catch (StripeException e) when (e.StripeError?.Code == "resource_missing")
            {
                return null;
            }
        }

        public EventoDoStripe LerAviso(string corpo, string cabecalhoDeAssinatura) =>
            LerAviso(corpo, cabecalhoDeAssinatura, _segredoDoWebhook ?? string.Empty);

        /// <summary>
        /// A conferência em si, sem depender da configuração: o teste usa esta com um segredo de teste.
        /// O Stripe assina "momento.corpo" com HMAC-SHA256; aviso com mais de 5 minutos é recusado (ataque de repetição).
        /// </summary>
        public static EventoDoStripe LerAviso(string corpo, string cabecalhoDeAssinatura, string segredo)
        {
            Event evento;
            try
            {
                evento = EventUtility.ConstructEvent(corpo, cabecalhoDeAssinatura, segredo, throwOnApiVersionMismatch: false);
            }
            catch (StripeException e)
            {
                throw new AvisoInvalidoException(e.Message);
            }

            return evento.Data.Object switch
            {
                Session sessao => new EventoDoStripe(evento.Id, evento.Type, sessao.SubscriptionId, sessao.CustomerId,
                    Guid.TryParse(sessao.ClientReferenceId, out var empresaId) ? empresaId : null),
                Subscription assinatura => new EventoDoStripe(evento.Id, evento.Type, assinatura.Id, assinatura.CustomerId,
                    Converter(assinatura).EmpresaId),
                _ => new EventoDoStripe(evento.Id, evento.Type, null, null, null)
            };
        }

        private static AssinaturaNoStripe Converter(Subscription assinatura) =>
            new(assinatura.Id,
                assinatura.CustomerId,
                assinatura.Status,
                //Desde 2025, o fim do período pago fica no item da assinatura
                assinatura.Items.Data.Select(i => i.CurrentPeriodEnd).DefaultIfEmpty(DateTime.UtcNow).Max(),
                assinatura.Metadata.TryGetValue("empresaId", out var valor) && Guid.TryParse(valor, out var empresaId) ? empresaId : null);
    }
}
