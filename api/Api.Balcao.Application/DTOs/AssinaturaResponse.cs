namespace Api.Balcao.Application.DTOs
{
    public record AssinaturaResponse(
            string plano, //o plano que vale agora: "Gratis" ou "Pro"
            string? status, //como está no Stripe (Ativa, Atrasada, Incompleta, Cancelada); nulo se nunca assinou
            DateTime? validaAte, //fim do período pago; nulo no Pro de cortesia
            int? limiteDeModulos, //2 no Grátis; nulo no Pro (todos)
            bool temAssinaturaNoStripe //mostra o botão "Gerenciar assinatura"
        );
}
