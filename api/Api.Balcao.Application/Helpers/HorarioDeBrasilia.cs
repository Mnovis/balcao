using System.Globalization;

namespace Api.Balcao.Application.Helpers
{
    /// <summary>
    /// O banco guarda UTC. Só textos que a pessoa lê (mensagens de erro e e-mails) e o "hoje"
    /// do calendário passam por aqui.
    /// </summary>
    public static class HorarioDeBrasilia
    {
        private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        private static readonly CultureInfo Brasil = new("pt-BR");

        public static DateTime Converter(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso);

        /// <summary>
        /// O dia de hoje no calendário de Brasília (o vencimento é comparado com ele).
        /// </summary>
        public static DateOnly Hoje() => DateOnly.FromDateTime(Converter(DateTime.UtcNow));

        /// <summary>
        /// Meia-noite de Brasília do dia, como instante UTC (o começo do dia numa consulta).
        /// </summary>
        public static DateTime InicioDoDia(DateOnly dia) =>
            TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), Fuso);

        /// <summary>
        /// "das 14:00 às 15:00 de 22/12"
        /// </summary>
        public static string Intervalo(DateTime inicioUtc, DateTime fimUtc)
        {
            var inicio = Converter(inicioUtc);
            var fim = Converter(fimUtc);
            return $"das {inicio.ToString("HH:mm", Brasil)} às {fim.ToString("HH:mm", Brasil)} de {inicio.ToString("dd/MM", Brasil)}";
        }
    }
}
