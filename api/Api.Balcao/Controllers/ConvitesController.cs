using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using Api.Balcao.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Route("api/v1/convites")]
    [ApiController]
    public class ConvitesController(IConviteService conviteService) : ControllerBase
    {
        [Authorize(Policy = Politicas.PodeGerenciarEquipe)] //Dono e Gerente; Atendente recebe 403
        [HttpPost]
        public async Task<IActionResult> PostAsync(ConvidarRequest request)
        {
            try
            {
                var response = await conviteService.Convidar(request);

                return StatusCode(201, response); //HTTP CREATED (201)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409)
            }
        }

        [Authorize(Policy = Politicas.PodeGerenciarEquipe)]
        [HttpPatch("cancelar/{id:guid}")]
        public async Task<IActionResult> CancelarAsync(Guid id)
        {
            try
            {
                var response = await conviteService.CancelarConvite(id);

                return Ok(response); //HTTP OK (200)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        //Página do link: quem abre ainda não tem login
        [AllowAnonymous]
        [HttpGet("{token}")]
        public async Task<IActionResult> GetAsync(string token)
        {
            try
            {
                var response = await conviteService.ObterConvite(token);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        [AllowAnonymous]
        [HttpPost("{token}/aceitar")]
        public async Task<IActionResult> AceitarAsync(string token, AceitarConviteRequest request)
        {
            try
            {
                var response = await conviteService.AceitarConvite(token, request);

                return Ok(response); //HTTP OK (200), já com o token da empresa
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (UnauthorizedAccessException e)
            {
                return StatusCode(401, new { mensagem = e.Message }); //HTTP UNAUTHORIZED (401)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
