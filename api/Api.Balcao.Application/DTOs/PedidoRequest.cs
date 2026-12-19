namespace Api.Balcao.Application.DTOs
{
    //Não tem TenantId nem preço: a empresa vem do token e o preço vem do cadastro do produto
    public record PedidoRequest(
            string tipo,
            Guid? clienteId,
            string? observacoes,
            List<ItemPedidoRequest>? itens
        );

    public record ItemPedidoRequest(
            Guid produtoId,
            decimal quantidade
        );
}
