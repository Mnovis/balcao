using Api.Balcao.Autorizacao;
using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Filters;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize] //Só com token: sem ele a resposta é 401
    [ModuloAtivo(Modulo.Estoque)] //Estoque desligado: 403
    [Route("api/v1/produtos/{produtoId}/movimentos")]
    [ApiController]
    public class MovimentosController(IEstoqueService estoqueService) : ControllerBase
    {
        [Authorize(Policy = Politicas.PodeEditarEstoque)] //Atendente só consulta: 403
        [HttpPost]
        public async Task<IActionResult> PostAsync(Guid produtoId, MovimentoRequest request)
        {
            try
            {
                var response = await estoqueService.LancarMovimento(produtoId, request);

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
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync(Guid produtoId)
        {
            try
            {
                var response = await estoqueService.ObterMovimentos(produtoId);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
