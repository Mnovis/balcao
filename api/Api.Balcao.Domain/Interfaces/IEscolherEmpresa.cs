namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// Para tarefas sem login (worker): escolhe a empresa que o DataContext enxerga neste escopo.
    /// Assim a tarefa usa os mesmos repositórios da API, com o mesmo filtro por empresa.
    /// </summary>
    public interface IEscolherEmpresa
    {
        #region Métodos Abstratos

        void Escolher(Guid tenantId);

        #endregion
    }
}
