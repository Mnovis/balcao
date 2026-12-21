using System.Security.Cryptography;
using System.Text;

namespace Api.Balcao.Application.Helpers
{
    /// <summary>
    /// Token de uso único para links enviados por e-mail (convite, redefinir senha).
    /// </summary>
    public static class TokenHelper
    {
        /// <summary>
        /// 32 bytes aleatórios em Base64 próprio para URL (sem + / =): 43 caracteres.
        /// </summary>
        public static string Gerar()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>
        /// SHA-256 em hexadecimal. Um hash rápido basta porque o token é longo e aleatório
        /// (ninguém adivinha por tentativa), diferente de uma senha escolhida por gente.
        /// </summary>
        public static string Hash(string token)
        {
            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }
    }
}
