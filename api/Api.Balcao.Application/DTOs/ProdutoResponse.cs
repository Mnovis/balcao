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
            DateTime dataCadastro,
            decimal? saldo, //nulo quando o produto não controla estoque
            bool estoqueBaixo //saldo igual ou abaixo do estoque mínimo
        );
}
