namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// Envia e-mail. No computador vai para o Mailpit; nos testes, para uma caixa falsa em memória.
    /// </summary>
    public interface IEmailService
    {
        #region Métodos Abstratos

        Task EnviarAsync(string para, string assunto, string html, string texto);

        #endregion
    }
}
