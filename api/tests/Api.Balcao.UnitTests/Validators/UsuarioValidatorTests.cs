using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Validators
{
    public class UsuarioValidatorTests
    {
        private readonly UsuarioValidator _validator = new();

        [Fact]
        public void UsuarioValidoPassa()
        {
            var resultado = _validator.Validate(DadosFalsos.Usuario());

            resultado.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData("mateus")]
        [InlineData("mateus@")]
        public void EmailInvalidoFalha(string email)
        {
            var usuario = DadosFalsos.Usuario();
            usuario.Email = email;

            var resultado = _validator.Validate(usuario);

            resultado.Errors.Should().Contain(e => e.PropertyName == "Email");
        }

        [Theory]
        [InlineData("Ab1!")]          //curta
        [InlineData("ABCDEFG1!")]     //sem minúscula
        [InlineData("abcdefg1!")]     //sem maiúscula
        [InlineData("Abcdefgh!")]     //sem número
        [InlineData("Abcdefg12")]     //sem caractere especial
        [InlineData("Abc 1234!")]     //com espaço
        public void SenhaFracaFalha(string senha)
        {
            var usuario = DadosFalsos.Usuario();
            usuario.Senha = senha;

            var resultado = _validator.Validate(usuario);

            resultado.Errors.Should().ContainSingle(e => e.PropertyName == "Senha");
        }
    }
}
