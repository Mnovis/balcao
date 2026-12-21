using Api.Balcao.Domain.Enums;

namespace Api.Balcao.Domain.Models
{
    //Resultados das consultas do painel: só os números somados no banco, nunca as linhas

    public record ValorPorDia(DateOnly Dia, decimal Valor);

    public record QuantidadePorDia(DateOnly Dia, int Quantidade);

    public record QuantidadePorStatus(StatusPedido Status, int Quantidade);

    public record ProdutoVendido(string Nome, decimal Quantidade, decimal Valor);

    public record HorasPorRecurso(Guid RecursoId, double Horas);

    public record PedidoExportado(DateTime Data, TipoPedido Tipo, StatusPedido Status, string? Cliente, List<ItemExportado> Itens, decimal Total, string? Observacoes);

    public record ItemExportado(string Produto, decimal Quantidade);
}
