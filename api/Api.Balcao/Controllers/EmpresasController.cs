using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Route("api/v1/empresas")]
    [ApiController]
    public class EmpresasController(IContaService contaService) : ControllerBase
    {
        //Cria a conta da empresa com o primeiro usuário como Dono
        [HttpPost("criar")]
        public async Task<IActionResult> CriarAsync(CriarContaRequest request)
        {
            try
            {
                var response = await contaService.CriarConta(request);

                return StatusCode(201, response); //HTTP CREATED (201)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (ApplicationException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409)
            }
        }
    }
}
