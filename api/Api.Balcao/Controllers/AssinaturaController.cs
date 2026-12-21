using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize(Policy = Politicas.PodeGerenciarPlano)] //Plano e assinatura: só o Dono
    [Route("api/v1/assinatura")]
    [ApiController]
    public class AssinaturaController(IAssinaturaService assinaturaService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAsync()
        {
            return Ok(await assinaturaService.ObterAssinatura()); //HTTP OK (200)
        }

        //Devolve a URL da página de pagamento do Stripe; o front leva o Dono para lá
        [HttpPost("checkout")]
        public Task<IActionResult> PostCheckoutAsync() => AbrirAsync(assinaturaService.AbrirCheckout);

        //Devolve a URL do portal do cliente no Stripe (cancelar, trocar o cartão)
        [HttpPost("portal")]
        public Task<IActionResult> PostPortalAsync() => AbrirAsync(assinaturaService.AbrirPortal);

        private async Task<IActionResult> AbrirAsync(Func<Task<Application.DTOs.UrlResponse>> abrir)
        {
            try
            {
                return Ok(await abrir()); //HTTP OK (200)
            }
            catch (PagamentosNaoConfiguradosException e)
            {
                return StatusCode(503, new { mensagem = e.Message }); //HTTP SERVICE UNAVAILABLE (503)
            }
            catch (ApplicationException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409)
            }
        }
    }
}
