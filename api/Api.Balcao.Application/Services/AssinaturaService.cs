using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Api.Balcao.Application.Services
{
    public class AssinaturaService(
        IAssinaturaRepository assinaturaRepository,
        IUsuarioRepository usuarioRepository,
        ITenantAtual tenantAtual,
        IPagamentos pagamentos,
        IConfiguration configuration) : IAssinaturaService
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

        //Método para abrir a página de pagamento do Pro
        public async Task<UrlResponse> AbrirCheckout()
        {
            if (!pagamentos.Configurado) throw new PagamentosNaoConfiguradosException();

            #region Quem já está no Pro não paga duas vezes

            var assinatura = await assinaturaRepository.ObterAsync();
            if (assinatura?.ProValeEm(DateTime.UtcNow) == true)
            {
                throw new ApplicationException("A empresa já está no Pro. Para cancelar ou trocar o cartão, use Gerenciar assinatura.");
            }

            #endregion

            //O e-mail do Dono já vem preenchido no Stripe; quem já foi cliente reaproveita o cadastro de lá
            var dono = await usuarioRepository.ObterPorIdAsync(tenantAtual.UsuarioId!.Value);
            var url = await pagamentos.CriarCheckoutAsync(tenantAtual.TenantId!.Value, assinatura?.StripeCustomerId, dono!.Email,
                $"{UrlDoFront()}/plano?pagamento=ok", $"{UrlDoFront()}/plano");

            return new UrlResponse(url);
        }

        //Método para abrir o portal do cliente no Stripe
        public async Task<UrlResponse> AbrirPortal()
        {
            if (!pagamentos.Configurado) throw new PagamentosNaoConfiguradosException();

            var assinatura = await assinaturaRepository.ObterAsync();
            if (assinatura?.StripeCustomerId is null)
            {
                throw new ApplicationException("A empresa ainda não tem assinatura no Stripe.");
            }

            return new UrlResponse(await pagamentos.CriarPortalAsync(assinatura.StripeCustomerId, $"{UrlDoFront()}/plano"));
        }

        private string UrlDoFront() => (configuration["App:UrlDoFront"] ?? "http://localhost:3000").TrimEnd('/');
    }
}
