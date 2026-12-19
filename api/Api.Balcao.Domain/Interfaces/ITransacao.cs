namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// Roda várias gravações como uma só: ou todas acontecem, ou nenhuma.
    /// </summary>
    public interface ITransacao
    {
        #region Métodos Abstratos

        Task ExecutarAsync(Func<Task> acao);

        #endregion
    }
}
