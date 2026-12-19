using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Validators;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Validators
{
    public class ClienteValidatorTests
    {
        private readonly ClienteValidator _validator = new();

        [Fact]
        public void ClienteValidoPassa()
        {
            var resultado = _validator.Validate(DadosFalsos.Cliente());

            resultado.IsValid.Should().BeTrue();
        }

        [Fact]
        public void ClienteSoComNomePassa()
        {
            var cliente = new Cliente { Nome = "Maria da Silva" };

            _validator.Validate(cliente).IsValid.Should().BeTrue();
        }

        [Fact]
        public void ClienteSemNomeFalha()
        {
            var cliente = DadosFalsos.Cliente();
            cliente.Nome = "   ";

            var resultado = _validator.Validate(cliente);

            resultado.Errors.Should().Contain(e => e.ErrorMessage == "Informe o nome do cliente.");
        }

        [Fact]
        public void TelefoneInvalidoFalha()
        {
            var cliente = DadosFalsos.Cliente();
            cliente.Telefone = "telefone123";

            var resultado = _validator.Validate(cliente);

            resultado.Errors.Should().ContainSingle(e => e.PropertyName == "Telefone");
        }

        [Fact]
        public void EmailInvalidoFalha()
        {
            var cliente = DadosFalsos.Cliente();
            cliente.Email = "maria.com";

            var resultado = _validator.Validate(cliente);

            resultado.Errors.Should().ContainSingle(e => e.PropertyName == "Email");
        }
    }
}
