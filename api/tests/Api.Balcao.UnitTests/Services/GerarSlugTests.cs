using Api.Balcao.Application.Services;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Services
{
    public class GerarSlugTests
    {
        [Theory]
        [InlineData("Tijolo", "tijolo")]
        [InlineData("Hamburgueria Tijolo", "hamburgueria-tijolo")]
        [InlineData("Açaí & Cia.", "acai-cia")]
        [InlineData("  Anilha   Academia  ", "anilha-academia")]
        [InlineData("Imobiliária São João 2", "imobiliaria-sao-joao-2")]
        [InlineData("!!!", "empresa")]
        public void GeraSlugSemAcentoNemEspaco(string nome, string esperado)
        {
            ContaService.GerarSlug(nome).Should().Be(esperado);
        }

        [Fact]
        public void SlugLongoEhCortadoEm50()
        {
            var slug = ContaService.GerarSlug(new string('a', 80));

            slug.Length.Should().Be(50);
        }
    }
}
