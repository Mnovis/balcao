using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Api.Balcao.Application.Helpers
{
    /// <summary>
    /// Gera o token JWT do usuário logado. Chave, emissor e validade vêm da configuração.
    /// </summary>
    public class JwtTokenHelper(string chave, string emissor, int expiracaoEmHoras)
    {
        //Método para gerar o TOKEN de quem entra numa empresa
        public (string Token, DateTime Expiracao) GerarToken(Guid usuarioId, string email, Guid tenantId, string perfil) =>
            Gerar(new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = usuarioId.ToString(), //Id do usuário
                [JwtRegisteredClaimNames.Email] = email,
                ["tenantId"] = tenantId.ToString(), //Empresa do usuário: base da separação dos dados
                ["role"] = perfil //Dono, Gerente ou Atendente
            });

        /// <summary>
        /// Token do administrador da plataforma: sem empresa e sem papel. A política padrão exige "tenantId",
        /// então este token só abre os endpoints que pedem a política AdministradorDaPlataforma.
        /// </summary>
        public (string Token, DateTime Expiracao) GerarTokenDeAdministrador(Guid usuarioId, string email) =>
            Gerar(new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = usuarioId.ToString(),
                [JwtRegisteredClaimNames.Email] = email,
                ["admin"] = "true"
            });

        private (string Token, DateTime Expiracao) Gerar(Dictionary<string, object> claims)
        {
            #region Calcular a data de geração e de expiração do TOKEN

            var dataAtual = DateTime.UtcNow;
            var dataExpiracao = dataAtual.AddHours(expiracaoEmHoras);

            #endregion

            #region Gerar a chave usada para assinar o TOKEN

            var signature = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave));

            #endregion

            #region Gerar os dados que serão gravados no conteúdo do TOKEN

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = emissor, //Nome da aplicação que gerou o token
                IssuedAt = dataAtual, //Data e hora de geração do token
                NotBefore = dataAtual, //Válido a partir de agora
                Expires = dataExpiracao, //Data de expiração do token
                Claims = claims,
                SigningCredentials = new SigningCredentials(signature, SecurityAlgorithms.HmacSha256)
            };

            #endregion

            return (new JsonWebTokenHandler().CreateToken(descriptor), dataExpiracao);
        }
    }
}
