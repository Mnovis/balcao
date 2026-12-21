namespace Api.Balcao.Domain.Enums
{
    /// <summary>
    /// O estado da assinatura no Stripe, traduzido: Ativa (pagou), Atrasada (a cobrança falhou, mas o período
    /// pago ainda vale), Incompleta (o primeiro pagamento não passou) e Cancelada.
    /// </summary>
    public enum StatusAssinatura
    {
        Ativa = 1,
        Atrasada = 2,
        Incompleta = 3,
        Cancelada = 4
    }
}
