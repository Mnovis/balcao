using Api.Balcao.Domain.Entities;

namespace Api.Balcao.Domain.Interfaces
{
    public interface IAssinaturaRepository
    {
        #region Métodos Abstratos

        /// <summary>
        /// A assinatura da empresa logada, ou nulo (plano Grátis).
        /// </summary>
        Task<Assinatura?> ObterAsync();

        Task<bool> ProValeAsync();

        //Os métodos abaixo são do webhook, que chega sem login: a empresa vem do aviso assinado pelo Stripe

        Task<Assinatura?> ObterPorAssinaturaDoStripeAsync(string assinaturaStripeId);
        Task<Assinatura?> ObterDaEmpresaAsync(Guid empresaId);
        Task<bool> AvisoJaTratadoAsync(string avisoId);

        /// <summary>
        /// Grava a assinatura e o aviso de uma vez (tudo ou nada). Devolve falso se o mesmo aviso
        /// chegou ao mesmo tempo por outro caminho e já foi gravado: aí nada muda.
        /// </summary>
        Task<bool> GravarComAvisoAsync(Assinatura assinatura, AvisoDoStripe aviso);

        #endregion
    }
}
