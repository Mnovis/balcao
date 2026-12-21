using Api.Balcao.Application.Services;
using Api.Balcao.Domain.Enums;
using FluentAssertions;

namespace Api.Balcao.UnitTests.Services
{
    public class AvisosDoStripeServiceTests
    {
        [Theory]
        [InlineData("active", StatusAssinatura.Ativa)]
        [InlineData("trialing", StatusAssinatura.Ativa)]
        [InlineData("past_due", StatusAssinatura.Atrasada)]
        [InlineData("incomplete", StatusAssinatura.Incompleta)]
        [InlineData("canceled", StatusAssinatura.Cancelada)]
        [InlineData("unpaid", StatusAssinatura.Cancelada)]
        [InlineData("incomplete_expired", StatusAssinatura.Cancelada)]
        public void StatusDoStripeViraUmDosQuatroDoBalcao(string noStripe, StatusAssinatura esperado)
        {
            AvisosDoStripeService.Traduzir(noStripe).Should().Be(esperado);
        }
    }
}
