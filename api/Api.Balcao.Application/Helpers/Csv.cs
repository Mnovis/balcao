using System.Globalization;
using System.Text;

namespace Api.Balcao.Application.Helpers
{
    /// <summary>
    /// CSV que o Excel em português abre direito: separador ";", vírgula nos centavos e BOM UTF-8 (acentos).
    /// </summary>
    public static class Csv
    {
        public static readonly CultureInfo Brasil = new("pt-BR");

        public static byte[] Montar(IEnumerable<string?[]> linhas)
        {
            var texto = new StringBuilder();
            foreach (var linha in linhas)
            {
                texto.Append(string.Join(';', linha.Select(Campo))).Append("\r\n");
            }

            //O BOM no começo avisa o Excel que o arquivo é UTF-8
            return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(texto.ToString())];
        }

        public static string Dinheiro(decimal valor) => valor.ToString("0.00", Brasil);

        public static string Quantidade(decimal valor) => valor.ToString("0.###", Brasil);

        /// <summary>
        /// Texto com ";", aspas ou quebra de linha vai entre aspas (com as aspas dobradas), para não quebrar a coluna.
        /// Texto que começa com =, +, - ou @ ganha um apóstrofo: o Excel não executa como fórmula
        /// algo que um cliente digitou no cadastro.
        /// </summary>
        private static string Campo(string? valor)
        {
            if (string.IsNullOrEmpty(valor)) return string.Empty;

            if ("=+-@".Contains(valor[0]) && !decimal.TryParse(valor, NumberStyles.Number, Brasil, out _)) valor = "'" + valor;

            return valor.IndexOfAny([';', '"', '\r', '\n']) >= 0
                ? $"\"{valor.Replace("\"", "\"\"")}\""
                : valor;
        }
    }
}
