using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Domain.Models;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// O Stripe avisa que algo mudou numa assinatura. A API confere que o aviso é dele, ignora o repetido
    /// e, em vez de confiar no conteúdo do aviso (que pode ter chegado fora de ordem), busca no Stripe
    /// o estado atual da assinatura e grava esse.
    /// </summary>
    public class AvisosDoStripeService(IPagamentos pagamentos, IAssinaturaRepository assinaturaRepository) : IAvisosDoStripeService
    {
        private static readonly string[] TiposTratados =
        [
            "checkout.session.completed",
            "customer.subscription.created",
            "customer.subscription.updated",
            "customer.subscription.deleted"
        ];

        public async Task ReceberAviso(string corpo, string cabecalhoDeAssinatura)
        {
            #region Conferir que o aviso veio do Stripe (lança AvisoInvalidoException)

            var aviso = pagamentos.LerAviso(corpo, cabecalhoDeAssinatura);

            #endregion

            #region Ignorar o que não interessa e o aviso repetido

            if (!TiposTratados.Contains(aviso.Tipo) || aviso.AssinaturaId is null) return;
            if (await assinaturaRepository.AvisoJaTratadoAsync(aviso.Id)) return;

            #endregion

            #region Buscar o estado atual no Stripe e achar a empresa

            var atual = await pagamentos.ObterAssinaturaAsync(aviso.AssinaturaId);
            if (atual is null) return; //assinatura que não existe no Stripe: nada a fazer

            var empresaId = aviso.EmpresaId ?? atual.EmpresaId;
            var assinatura = await assinaturaRepository.ObterPorAssinaturaDoStripeAsync(atual.Id)
                ?? (empresaId is Guid id ? await assinaturaRepository.ObterDaEmpresaAsync(id) : null);

            if (assinatura is null)
            {
                if (empresaId is null) return; //sem empresa no aviso nem na assinatura: não é do Balcão
                assinatura = new Assinatura { TenantId = empresaId.Value };
            }

            var status = Traduzir(atual.Status);

            //Uma assinatura antiga e encerrada não pode apagar a nova: a empresa assinou de novo depois de cancelar
            if (assinatura.StripeSubscriptionId is not null && assinatura.StripeSubscriptionId != atual.Id
                && status is not (StatusAssinatura.Ativa or StatusAssinatura.Atrasada))
            {
                return;
            }

            #endregion

            #region Gravar a assinatura e o aviso de uma vez

            assinatura.Plano = Plano.Pro;
            assinatura.Status = status;
            assinatura.StripeCustomerId = atual.ClienteId;
            assinatura.StripeSubscriptionId = atual.Id;
            assinatura.ValidaAte = atual.FimDoPeriodo;
            assinatura.DataAtualizacao = DateTime.UtcNow;

            await assinaturaRepository.GravarComAvisoAsync(assinatura, new AvisoDoStripe { Id = aviso.Id, Tipo = aviso.Tipo });

            #endregion
        }

        //Os estados do Stripe, nos quatro que o Balcão usa
        public static StatusAssinatura Traduzir(string statusNoStripe) => statusNoStripe switch
        {
            "active" or "trialing" => StatusAssinatura.Ativa,
            "past_due" => StatusAssinatura.Atrasada,
            "incomplete" => StatusAssinatura.Incompleta,
            _ => StatusAssinatura.Cancelada //canceled, unpaid, incomplete_expired, paused
        };
    }
}
