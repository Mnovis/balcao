using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Route("api/v1/usuarios")]
    [ApiController]
    public class UsuariosController(IUsuarioService usuarioService, ISenhaService senhaService) : ControllerBase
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

        //Sempre a mesma resposta, exista o email ou não: ninguém descobre quem tem conta
        [HttpPost("esqueci-senha")]
        public async Task<IActionResult> EsqueciSenhaAsync(EsqueciSenhaRequest request)
        {
            await senhaService.EsqueciSenha(request.email);

            return Ok(new { mensagem = "Se este email tiver conta no Balcão, enviamos um link para criar uma senha nova." }); //HTTP OK (200)
        }

        [HttpPost("redefinir-senha")]
        public async Task<IActionResult> RedefinirSenhaAsync(RedefinirSenhaRequest request)
        {
            try
            {
                await senhaService.RedefinirSenha(request.token, request.senha);

                return Ok(new { mensagem = "Senha alterada. Entre com a senha nova." }); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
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
