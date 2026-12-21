using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [AllowAnonymous] //Quem chama é o Stripe, sem login: a assinatura do aviso é a autenticação
    [Route("api/v1/stripe")]
    [ApiController]
    public class StripeController(IAvisosDoStripeService avisosDoStripeService) : ControllerBase
    {
        [HttpPost("webhook")]
        public async Task<IActionResult> PostWebhookAsync()
        {
            //O corpo cru, byte a byte: a assinatura do Stripe é calculada sobre o texto exato que ele mandou
            using var leitor = new StreamReader(Request.Body);
            var corpo = await leitor.ReadToEndAsync();

            try
            {
                await avisosDoStripeService.ReceberAviso(corpo, Request.Headers["Stripe-Signature"].ToString());
                return Ok(); //HTTP OK (200): o Stripe para de reenviar
            }
            catch (AvisoInvalidoException)
            {
                return StatusCode(400, new { mensagem = "Assinatura do aviso inválida." }); //HTTP BAD REQUEST (400)
            }
        }
    }
}
