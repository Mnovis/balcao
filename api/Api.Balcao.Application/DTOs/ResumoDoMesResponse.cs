namespace Api.Balcao.Application.DTOs
{
    public record ResumoDoMesResponse(
            string mes, //"2026-12"
            decimal recebido,
            decimal aReceber,
            decimal aReceberVencido,
            decimal pago,
            decimal aPagar,
            decimal aPagarVencido,
            decimal saldo //recebido menos pago
        );
}
