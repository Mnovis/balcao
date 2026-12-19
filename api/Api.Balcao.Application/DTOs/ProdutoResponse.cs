namespace Api.Balcao.Application.DTOs
{
    public record ProdutoResponse(
            Guid id,
            string nome,
            string? sku,
            decimal preco,
            decimal? custo,
            string unidade,
            decimal estoqueMinimo,
            bool controlaEstoque,
            bool ativo,
            DateTime dataCadastro
        );
}
