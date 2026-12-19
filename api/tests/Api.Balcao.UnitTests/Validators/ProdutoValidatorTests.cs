using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Validators
{
    public class ProdutoValidatorTests
    {
        private readonly ProdutoValidator _validator = new();

        [Fact]
        public void ProdutoValidoPassa()
        {
            _validator.Validate(DadosFalsos.Produto()).IsValid.Should().BeTrue();
        }

        [Fact]
        public void ProdutoSemSkuESemCustoPassa()
        {
            var produto = new Produto { Nome = "X-Tudo", Preco = 32.90m, Unidade = "un" };

            _validator.Validate(produto).IsValid.Should().BeTrue();
        }

        [Fact]
        public void ProdutoSemNomeESemUnidadeFalha()
        {
            var produto = DadosFalsos.Produto();
            produto.Nome = " ";
            produto.Unidade = "";

            var mensagens = _validator.Validate(produto).Errors.Select(e => e.ErrorMessage);

            mensagens.Should().Contain("Informe o nome do produto.")
                .And.Contain("Informe a unidade do produto (un, kg, saco...).");
        }

        [Theory]
        [InlineData(-0.01)]
        [InlineData(10.999)]
        public void PrecoNegativoOuComMaisDeDuasCasasFalha(double preco)
        {
            var produto = DadosFalsos.Produto();
            produto.Preco = (decimal)preco;

            _validator.Validate(produto).Errors.Should().ContainSingle(e => e.PropertyName == "Preco");
        }

        [Fact]
        public void CustoEEstoqueMinimoNegativosFalham()
        {
            var produto = DadosFalsos.Produto();
            produto.Custo = -1;
            produto.EstoqueMinimo = -1;

            var campos = _validator.Validate(produto).Errors.Select(e => e.PropertyName);

            campos.Should().BeEquivalentTo("Custo", "EstoqueMinimo");
        }

        [Fact]
        public void EstoqueMinimoComTresCasasPassa()
        {
            var produto = DadosFalsos.Produto();
            produto.EstoqueMinimo = 1.5m;
            produto.Unidade = "kg";

            _validator.Validate(produto).IsValid.Should().BeTrue();
        }
    }
}
