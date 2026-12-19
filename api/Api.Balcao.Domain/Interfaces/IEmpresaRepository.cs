namespace Api.Balcao.Domain.Interfaces
{
    public interface IEmpresaRepository
    {
        #region Métodos Abstratos

        Task<bool> ExisteSlugAsync(string slug);

        #endregion
    }
}
