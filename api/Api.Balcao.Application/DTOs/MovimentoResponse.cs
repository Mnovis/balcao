namespace Api.Balcao.Application.DTOs
{
    public record MovimentoResponse(
            Guid id,
            string tipo,
            decimal quantidade,
            string? motivo,
            Guid? pedidoId,
            DateTime dataCadastro,
            decimal saldoApos
        );
}
