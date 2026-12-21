using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// O plano de uma empresa. Sem linha, a empresa está no Grátis.
    /// Quem muda o Pro é o webhook do Stripe; os dados de exemplo ganham o Pro de cortesia (sem Stripe e sem data de fim).
    /// </summary>
    public class Assinatura
    {
        //Quantos módulos o plano Grátis deixa ligados ao mesmo tempo
        public const int ModulosNoGratis = 2;

        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Empresa da assinatura. Com login, vem do token; no webhook, vem do Stripe (client_reference_id).
        /// </summary>
        public Guid TenantId { get; set; }

        public Plano Plano { get; set; } = Plano.Gratis;
        public StatusAssinatura Status { get; set; } = StatusAssinatura.Ativa;
        public string? StripeCustomerId { get; set; }
        public string? StripeSubscriptionId { get; set; }

        /// <summary>
        /// Fim do período pago no Stripe (UTC). Nulo no Pro de cortesia, que não vence.
        /// </summary>
        public DateTime? ValidaAte { get; set; }

        public DateTime DataAtualizacao { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// O Pro vale com a assinatura ativa ou com o pagamento atrasado, até o fim do período já pago.
        /// </summary>
        public bool ProValeEm(DateTime agora) =>
            Plano == Plano.Pro
            && Status is StatusAssinatura.Ativa or StatusAssinatura.Atrasada
            && (ValidaAte is null || ValidaAte > agora);

        /// <summary>
        /// Dos módulos que o Dono deixou ligados, quais valem: no Pro, todos; no Grátis, os 2 primeiros na ordem
        /// do menu. Quando o Pro acaba, nada é desligado no banco: os módulos que passam do limite só param de valer.
        /// </summary>
        public static List<Modulo> ModulosQueValem(IEnumerable<Modulo> ligados, bool pro)
        {
            var emOrdem = ligados.Order();
            return (pro ? emOrdem : emOrdem.Take(ModulosNoGratis)).ToList();
        }
    }
}
