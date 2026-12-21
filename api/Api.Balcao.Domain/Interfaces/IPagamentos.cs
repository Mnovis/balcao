using Api.Balcao.Domain.Models;

namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// A conversa com o serviço de pagamento (Stripe). Nos testes entra um falso, e o CI roda sem chave nenhuma.
    /// </summary>
    public interface IPagamentos
    {
        #region Métodos Abstratos

        /// <summary>
        /// Falso quando a chave do Stripe não foi configurada: o botão de assinar responde 503.
        /// </summary>
        bool Configurado { get; }

        /// <summary>
        /// Abre a página de pagamento do Stripe para o Pro e devolve a URL dela.
        /// </summary>
        Task<string> CriarCheckoutAsync(Guid empresaId, string? clienteId, string email, string urlDeSucesso, string urlDeCancelamento);

        /// <summary>
        /// Abre o portal do cliente do Stripe (cancelar, trocar o cartão) e devolve a URL dele.
        /// </summary>
        Task<string> CriarPortalAsync(string clienteId, string urlDeVolta);

        /// <summary>
        /// Busca no Stripe o estado atual da assinatura (o aviso pode ter chegado fora de ordem). Nulo se não existe.
        /// </summary>
        Task<AssinaturaNoStripe?> ObterAssinaturaAsync(string assinaturaId);

        /// <summary>
        /// Confere a assinatura do aviso com o segredo do webhook e lê o que interessa.
        /// Lança AvisoInvalidoException se a assinatura não bate ou é antiga.
        /// </summary>
        EventoDoStripe LerAviso(string corpo, string cabecalhoDeAssinatura);

        #endregion
    }

    public class AvisoInvalidoException(string mensagem) : Exception(mensagem);
}
