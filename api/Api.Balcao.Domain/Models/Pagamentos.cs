namespace Api.Balcao.Domain.Models
{
    //O que o resto do sistema precisa saber do Stripe, sem depender da biblioteca dele

    /// <summary>
    /// Um aviso (webhook) do Stripe já conferido. EmpresaId vem do client_reference_id do checkout
    /// ou do metadata "empresaId" da assinatura.
    /// </summary>
    public record EventoDoStripe(string Id, string Tipo, string? AssinaturaId, string? ClienteId, Guid? EmpresaId);

    /// <summary>
    /// O estado atual de uma assinatura no Stripe. Status como o Stripe escreve ("active", "past_due", "canceled"...).
    /// </summary>
    public record AssinaturaNoStripe(string Id, string ClienteId, string Status, DateTime FimDoPeriodo, Guid? EmpresaId);
}
