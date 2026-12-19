using Api.Balcao.Application.DTOs;

namespace Api.Balcao.Application.Interfaces
{
    public interface IProdutoService
    {
        #region Métodos Abstratos

        Task<ProdutoResponse> CriarProduto(ProdutoRequest request);
        Task<ProdutoResponse> AtualizarProduto(Guid id, ProdutoRequest request);
        Task<ProdutoResponse> AlterarSituacaoProduto(Guid id, bool ativo);
        Task<ProdutoResponse> ObterProdutoPorId(Guid id);
        Task<List<ProdutoResponse>> ObterTodosProdutos();

        #endregion
    }
}
