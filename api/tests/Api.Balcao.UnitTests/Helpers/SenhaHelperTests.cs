using Api.Balcao.Application.Helpers;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Helpers
{
    public class SenhaHelperTests
    {
        [Fact]
        public void MesmaSenhaGeraHashesDiferentes()
        {
            //O salt aleatório faz duas pessoas com a mesma senha terem hashes diferentes no banco
            var hash1 = SenhaHelper.GerarHash("Senha@123");
            var hash2 = SenhaHelper.GerarHash("Senha@123");

            hash1.Should().NotBe(hash2);
            hash1.Should().NotContain("Senha@123");
        }

        [Fact]
        public void SenhaCertaConfere()
        {
            var hash = SenhaHelper.GerarHash("Senha@123");

            SenhaHelper.Verificar("Senha@123", hash).Should().BeTrue();
        }

        [Theory]
        [InlineData("Senha@124")]
        [InlineData("senha@123")]
        [InlineData("")]
        public void SenhaErradaNaoConfere(string senhaDigitada)
        {
            var hash = SenhaHelper.GerarHash("Senha@123");

            SenhaHelper.Verificar(senhaDigitada, hash).Should().BeFalse();
        }

        [Theory]
        [InlineData("")]
        [InlineData("texto-qualquer")]
        [InlineData("100000.nao-e-base64.nem-isso")]
        public void HashMalFormadoNaoConfere(string hashGuardado)
        {
            SenhaHelper.Verificar("Senha@123", hashGuardado).Should().BeFalse();
        }
    }
}
