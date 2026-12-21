using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize(Policy = Politicas.PodeGerenciarEquipe)] //Dono e Gerente; Atendente recebe 403
    [Route("api/v1/equipe")]
    [ApiController]
    public class EquipeController(IEquipeService equipeService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAsync()
        {
            var response = await equipeService.ObterEquipe();

            return Ok(response); //HTTP OK (200)
        }

        [HttpDelete("{usuarioId:guid}")]
        public async Task<IActionResult> DeleteAsync(Guid usuarioId)
        {
            try
            {
                var response = await equipeService.RemoverMembro(usuarioId);

                return Ok(response); //HTTP OK (200)
            }
            catch (UnauthorizedAccessException e)
            {
                return StatusCode(403, new { mensagem = e.Message }); //HTTP FORBIDDEN (403)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
