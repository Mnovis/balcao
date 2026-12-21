namespace Api.Balcao.Application.Interfaces
{
    public interface ISenhaService
    {
        #region Métodos Abstratos

        Task EsqueciSenha(string email);

        Task RedefinirSenha(string token, string senha);

        #endregion
    }
}
