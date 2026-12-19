using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Route("api/v1/usuarios")]
    [ApiController]
    public class UsuariosController(IUsuarioService usuarioService) : ControllerBase
    {
        [HttpPost("autenticar")]
        public async Task<IActionResult> AutenticarAsync(AutenticarUsuarioRequest request)
        {
            try
            {
                var response = await usuarioService.AutenticarUsuario(request);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(401, new { mensagem = e.Message }); //HTTP UNAUTHORIZED (401)
            }
        }
    }
}
