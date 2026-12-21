namespace Api.Balcao.Domain.Interfaces
{
    public interface IEventos
    {
        /// <summary>
        /// Chama, na hora e no mesmo processo, todos que reagem ao evento.
        /// Dentro de uma transação, quem reage grava junto: se um falhar, nada grava.
        /// </summary>
        Task PublicarAsync<TEvento>(TEvento evento);
    }
}
