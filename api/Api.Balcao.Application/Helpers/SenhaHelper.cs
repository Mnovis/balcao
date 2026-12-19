using System.Security.Cryptography;

namespace Api.Balcao.Application.Helpers
{
    /// <summary>
    /// Hash de senha com PBKDF2 (o mesmo algoritmo do ASP.NET Core Identity) e salt aleatório.
    /// Formato guardado no banco: "iteracoes.salt.hash", com salt e hash em Base64.
    /// </summary>
    public static class SenhaHelper
    {
        private const int Iteracoes = 100_000;
        private const int TamanhoSalt = 16;
        private const int TamanhoHash = 32;
        private static readonly HashAlgorithmName Algoritmo = HashAlgorithmName.SHA512;

        //Método para gerar o hash da senha
        public static string GerarHash(string senha)
        {
            var salt = RandomNumberGenerator.GetBytes(TamanhoSalt);
            var hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, Algoritmo, TamanhoHash);

            return $"{Iteracoes}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        //Método para conferir se a senha digitada gera o mesmo hash que está no banco
        public static bool Verificar(string senha, string hashGuardado)
        {
            var partes = hashGuardado.Split('.');
            if (partes.Length != 3 || !int.TryParse(partes[0], out var iteracoes)) return false;

            try
            {
                var salt = Convert.FromBase64String(partes[1]);
                var hashEsperado = Convert.FromBase64String(partes[2]);
                var hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, iteracoes, Algoritmo, hashEsperado.Length);

                //Compara em tempo constante, para o tempo de resposta não dar pistas da senha
                return CryptographicOperations.FixedTimeEquals(hash, hashEsperado);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
