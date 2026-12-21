using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize] //Só com token: sem ele a resposta é 401
    [Route("api/v1/modulos")]
    [ApiController]
    public class ModulosController(IModuloService moduloService) : ControllerBase
    {
        //Todos da empresa veem quais módulos estão ligados (o front monta o menu com isso)
        [HttpGet]
        public async Task<IActionResult> GetAllAsync()
        {
            var response = await moduloService.ObterModulos();

            return Ok(response); //HTTP OK (200)
        }

        //Só o Dono liga e desliga módulos: Gerente e Atendente recebem 403
        [Authorize(Policy = Politicas.PodeGerenciarModulos)]
        [HttpPut("{modulo}")]
        public async Task<IActionResult> PutAsync(string modulo, ModuloRequest request)
        {
            try
            {
                var response = await moduloService.AlterarModulo(modulo, request);

                return Ok(response); //HTTP OK (200)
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
    }
}
