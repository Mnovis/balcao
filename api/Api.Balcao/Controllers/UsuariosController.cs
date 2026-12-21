using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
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

        //Quem está em várias empresas troca de uma para outra e recebe um token novo
        [Authorize]
        [HttpPost("trocar-empresa")]
        public async Task<IActionResult> TrocarEmpresaAsync(TrocarEmpresaRequest request)
        {
            try
            {
                var response = await usuarioService.TrocarEmpresa(request);

                return Ok(response); //HTTP OK (200)
            }
            catch (UnauthorizedAccessException e)
            {
                return StatusCode(403, new { mensagem = e.Message }); //HTTP FORBIDDEN (403)
            }
        }
    }
}
