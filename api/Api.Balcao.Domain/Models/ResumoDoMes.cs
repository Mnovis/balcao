namespace Api.Balcao.Domain.Models
{
    /// <summary>
    /// Totais do caixa num mês (pelo vencimento), somados no banco.
    /// </summary>
    public record ResumoDoMes(
            decimal Recebido,
            decimal AReceber,
            decimal AReceberVencido,
            decimal Pago,
            decimal APagar,
            decimal APagarVencido
        );
}
