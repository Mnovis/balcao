using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;

namespace Api.Balcao.Application.Services
{
    public class AssinaturaService(IAssinaturaRepository assinaturaRepository) : IAssinaturaService
    {
        //Método para consultar o plano da empresa logada
        public async Task<AssinaturaResponse> ObterAssinatura()
        {
            var assinatura = await assinaturaRepository.ObterAsync();
            var pro = assinatura?.ProValeEm(DateTime.UtcNow) ?? false;

            return new AssinaturaResponse(
                (pro ? Plano.Pro : Plano.Gratis).ToString(),
                assinatura?.Status.ToString(),
                assinatura?.ValidaAte is DateTime validaAte ? DateTime.SpecifyKind(validaAte, DateTimeKind.Utc) : null,
                pro ? null : Assinatura.ModulosNoGratis,
                assinatura?.StripeCustomerId is not null);
        }
    }
}
