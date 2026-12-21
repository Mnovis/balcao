namespace Api.Balcao.Domain.Interfaces
{
    /// <summary>
    /// Quem quer reagir a um evento implementa esta interface e se registra na injeção de dependência.
    /// </summary>
    public interface IReagirA<TEvento>
    {
        Task ReagirAsync(TEvento evento);
    }
}
