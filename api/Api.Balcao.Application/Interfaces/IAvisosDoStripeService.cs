namespace Api.Balcao.Application.Interfaces
{
    public interface IAvisosDoStripeService
    {
        #region Métodos Abstratos

        /// <summary>
        /// Trata um aviso (webhook) do Stripe. Lança AvisoInvalidoException se a assinatura do aviso não confere.
        /// </summary>
        Task ReceberAviso(string corpo, string cabecalhoDeAssinatura);

        #endregion
    }
}
