using Api.Balcao.Application.Helpers;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Helpers
{
    public class TokenHelperTests
    {
        [Fact]
        public void TokenEAleatorioEServeNaUrl()
        {
            var tokens = Enumerable.Range(0, 100).Select(_ => TokenHelper.Gerar()).ToList();

            tokens.Should().OnlyHaveUniqueItems();
            tokens.Should().AllSatisfy(t => t.Should().MatchRegex("^[A-Za-z0-9_-]{43}$"));
        }

        [Fact]
        public void HashESempreOMesmoParaOMesmoToken()
        {
            var token = TokenHelper.Gerar();

            TokenHelper.Hash(token).Should().Be(TokenHelper.Hash(token)).And.HaveLength(64);
            TokenHelper.Hash(token).Should().NotBe(TokenHelper.Hash(TokenHelper.Gerar()));
        }
    }
}
