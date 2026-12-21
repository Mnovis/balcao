using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Exceptions;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class ConviteTests
    {
        private static readonly DateTime Agora = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

        private static Convite NovoConvite() => new() { DataCadastro = Agora, ExpiraEm = Agora.AddDays(Convite.DiasDeValidade) };

        [Fact]
        public void ConvitePendenteEAceitoUmaVezSo()
        {
            var convite = NovoConvite();

            convite.Aceitar(Agora.AddDays(1));

            convite.AceitoEm.Should().Be(Agora.AddDays(1));
            convite.Invoking(c => c.Aceitar(Agora.AddDays(2)))
                .Should().Throw<ApplicationException>().WithMessage(Convite.Invalido);
        }

        [Fact]
        public void ConviteVencidoNaoEAceito()
        {
            var convite = NovoConvite();

            convite.Pendente(Agora.AddDays(Convite.DiasDeValidade)).Should().BeFalse();
            convite.Invoking(c => c.Aceitar(Agora.AddDays(8))).Should().Throw<ApplicationException>();
        }

        [Fact]
        public void ConviteCanceladoNaoEAceitoNemCanceladoDeNovo()
        {
            var convite = NovoConvite();

            convite.Cancelar(Agora);

            convite.Invoking(c => c.Aceitar(Agora)).Should().Throw<ApplicationException>().WithMessage(Convite.Invalido);
            convite.Invoking(c => c.Cancelar(Agora)).Should().Throw<ConflitoException>();
        }

        [Theory]
        [InlineData(Perfil.Dono, Perfil.Gerente, true)]
        [InlineData(Perfil.Dono, Perfil.Atendente, true)]
        [InlineData(Perfil.Dono, Perfil.Dono, false)]
        [InlineData(Perfil.Gerente, Perfil.Atendente, true)]
        [InlineData(Perfil.Gerente, Perfil.Gerente, false)]
        [InlineData(Perfil.Gerente, Perfil.Dono, false)]
        [InlineData(Perfil.Atendente, Perfil.Atendente, false)]
        public void QuemPodeRemoverQuem(string quemRemove, string removido, bool pode)
        {
            Perfil.PodeRemover(quemRemove, removido).Should().Be(pode);
        }
    }
}
