using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IRecursoService
    {
        #region Métodos Abstratos

        Task<RecursoResponse> CriarRecurso(RecursoRequest request);
        Task<RecursoResponse> AtualizarRecurso(Guid id, RecursoRequest request);
        Task<RecursoResponse> AlterarSituacaoRecurso(Guid id, bool ativo);
        Task<RecursoResponse> ObterRecursoPorId(Guid id);
        Task<List<RecursoResponse>> ObterTodosRecursos();

        #endregion
    }
}
