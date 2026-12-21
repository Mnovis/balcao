namespace Api.Balcao.Domain.Enums
{
    /// <summary>
    /// Marcado é o único status que muda. Concluído e cancelado são finais.
    /// </summary>
    public enum StatusAgendamento
    {
        Marcado = 1,
        Concluido = 2,
        Cancelado = 3
    }
}
