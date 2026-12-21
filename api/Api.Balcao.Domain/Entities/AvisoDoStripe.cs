namespace Api.Balcao.Domain.Entities
{
    /// <summary>
    /// Um aviso (webhook) do Stripe já tratado. O Stripe pode mandar o mesmo aviso mais de uma vez:
    /// o id dele é a chave da tabela, então o repetido não grava nada de novo.
    /// </summary>
    public class AvisoDoStripe
    {
        public string Id { get; set; } = string.Empty; //"evt_..."
        public string Tipo { get; set; } = string.Empty;
        public DateTime RecebidoEm { get; set; } = DateTime.UtcNow;
    }
}
