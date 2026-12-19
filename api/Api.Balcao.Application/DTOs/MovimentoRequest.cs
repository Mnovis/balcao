namespace Api.Balcao.Application.DTOs
{
    //Lançamento manual: a quantidade é sempre positiva na entrada e na saída;
    //no ajuste, positiva soma e negativa subtrai
    public record MovimentoRequest(
            string tipo,
            decimal quantidade,
            string? motivo
        );
}
