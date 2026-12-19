namespace Api.Balcao.Application.DTOs
{
    //Não tem TenantId: a empresa vem do token, nunca do front.
    //Também não tem "ativo": para isso existem os endpoints de ativar e desativar.
    public record ProdutoRequest(
            string nome,
            string? sku,
            decimal preco,
            decimal? custo,
            string unidade,
            decimal estoqueMinimo,
            bool controlaEstoque
        );
}
