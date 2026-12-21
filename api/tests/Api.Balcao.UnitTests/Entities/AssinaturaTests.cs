using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Entities
{
    public class AssinaturaTests
    {
        private static readonly DateTime Agora = new(2026, 12, 21, 15, 0, 0, DateTimeKind.Utc);

        [Theory]
        [InlineData(Plano.Pro, StatusAssinatura.Ativa, 1, true)]
        [InlineData(Plano.Pro, StatusAssinatura.Atrasada, 1, true)] //a cobrança falhou, mas o período pago ainda vale
        [InlineData(Plano.Pro, StatusAssinatura.Ativa, -1, false)] //o período pago acabou
        [InlineData(Plano.Pro, StatusAssinatura.Cancelada, 1, false)]
        [InlineData(Plano.Pro, StatusAssinatura.Incompleta, 1, false)]
        [InlineData(Plano.Gratis, StatusAssinatura.Ativa, 1, false)]
        public void ProValeSoAtivoOuAtrasadoDentroDoPeriodoPago(Plano plano, StatusAssinatura status, int diasAteOFim, bool vale)
        {
            new Assinatura { Plano = plano, Status = status, ValidaAte = Agora.AddDays(diasAteOFim) }.ProValeEm(Agora).Should().Be(vale);
        }

        [Fact]
        public void ProDeCortesiaNaoVence()
        {
            new Assinatura { Plano = Plano.Pro, Status = StatusAssinatura.Ativa, ValidaAte = null }.ProValeEm(Agora).Should().BeTrue();
        }

        [Fact]
        public void NoGratisValemOsDoisPrimeirosNaOrdemDoMenu()
        {
            Modulo[] ligados = [Modulo.Relatorios, Modulo.Agenda, Modulo.Pedidos];

            Assinatura.ModulosQueValem(ligados, pro: false).Should().Equal(Modulo.Pedidos, Modulo.Agenda);
            Assinatura.ModulosQueValem(ligados, pro: true).Should().Equal(Modulo.Pedidos, Modulo.Agenda, Modulo.Relatorios);
        }
    }
}
