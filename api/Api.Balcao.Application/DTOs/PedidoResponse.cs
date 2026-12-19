namespace Api.Balcao.Application.DTOs
{
    public record PedidoResponse(
            Guid id,
            string tipo,
            string status,
            Guid? clienteId,
            string? clienteNome,
            string? observacoes,
            decimal total,
            DateTime dataCadastro,
            DateTime dataAtualizacao,
            List<ItemPedidoResponse> itens
        );

    public record ItemPedidoResponse(
            Guid produtoId,
            string produtoNome,
            string unidade,
            decimal quantidade,
            decimal precoUnitario,
            decimal total
        );
}
