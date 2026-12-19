using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Validators
{
    public class EmpresaValidatorTests
    {
        private readonly EmpresaValidator _validator = new();

        [Fact]
        public void EmpresaValidaPassa()
        {
            var resultado = _validator.Validate(DadosFalsos.Empresa());

            resultado.IsValid.Should().BeTrue();
        }

        [Fact]
        public void EmpresaSemNomeFalha()
        {
            var empresa = DadosFalsos.Empresa();
            empresa.Nome = string.Empty;

            var resultado = _validator.Validate(empresa);

            resultado.Errors.Should().Contain(e => e.ErrorMessage == "Informe o nome da empresa.");
        }

        [Theory]
        [InlineData("tijolo")]
        [InlineData("loja-do-ze")]
        [InlineData("anilha-2")]
        public void SlugNoFormatoCertoPassa(string slug)
        {
            var empresa = DadosFalsos.Empresa();
            empresa.Slug = slug;

            _validator.Validate(empresa).IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("Tijolo")]
        [InlineData("loja do ze")]
        [InlineData("açaí")]
        [InlineData("-tijolo")]
        [InlineData("tijolo-")]
        [InlineData("loja--ze")]
        public void SlugForaDoFormatoFalha(string slug)
        {
            var empresa = DadosFalsos.Empresa();
            empresa.Slug = slug;

            var resultado = _validator.Validate(empresa);

            resultado.Errors.Should().ContainSingle(e => e.PropertyName == "Slug");
        }
    }
}
