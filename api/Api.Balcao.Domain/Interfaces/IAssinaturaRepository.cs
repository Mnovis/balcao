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

        #endregion
    }
}
