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
    }
}
