using Api.Balcao.Application.Helpers;
using FluentAssertions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Api.Balcao.UnitTests.Helpers
{
    public class JwtTokenHelperTests
    {
        private const string Chave = "chave-de-teste-com-mais-de-32-caracteres!";

        [Fact]
        public async Task TokenTrazUsuarioEmpresaEPerfilEValeUmaHora()
        {
            var usuarioId = Guid.NewGuid();
            var tenantId = Guid.NewGuid();
            var helper = new JwtTokenHelper(Chave, "Api.Balcao", 1);

            var (token, expiracao) = helper.GerarToken(usuarioId, "dono@tijolo.com", tenantId, "Dono");

            //Valida a assinatura com a mesma chave, como a API faz a cada requisição
            var resultado = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
            {
                ValidIssuer = "Api.Balcao",
                ValidateAudience = false,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Chave))
            });

            resultado.IsValid.Should().BeTrue();
            resultado.Claims["sub"].Should().Be(usuarioId.ToString());
            resultado.Claims["email"].Should().Be("dono@tijolo.com");
            resultado.Claims["tenantId"].Should().Be(tenantId.ToString());
            resultado.Claims["role"].Should().Be("Dono");
            expiracao.Should().BeCloseTo(DateTime.UtcNow.AddHours(1), TimeSpan.FromSeconds(10));
        }

        [Fact]
        public async Task TokenAssinadoComOutraChaveEhRecusado()
        {
            var helper = new JwtTokenHelper("outra-chave-com-mais-de-32-caracteres!!", "Api.Balcao", 1);
            var (token, _) = helper.GerarToken(Guid.NewGuid(), "x@x.com", Guid.NewGuid(), "Dono");

            var resultado = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
            {
                ValidIssuer = "Api.Balcao",
                ValidateAudience = false,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Chave))
            });

            resultado.IsValid.Should().BeFalse();
        }
    }
}
