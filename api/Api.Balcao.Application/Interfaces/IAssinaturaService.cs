using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IAssinaturaService
    {
        #region Métodos Abstratos

        Task<AssinaturaResponse> ObterAssinatura();

        /// <summary>
        /// A página de pagamento do Pro no Stripe.
        /// </summary>
        Task<UrlResponse> AbrirCheckout();

        /// <summary>
        /// O portal do cliente no Stripe, para cancelar ou trocar o cartão.
        /// </summary>
        Task<UrlResponse> AbrirPortal();

        #endregion
    }

    public class PagamentosNaoConfiguradosException()
        : Exception("O pagamento ainda não foi configurado neste ambiente (falta a chave do Stripe).");
}
