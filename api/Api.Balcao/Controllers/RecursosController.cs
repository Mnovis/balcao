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
    [ModuloAtivo(Modulo.Agenda)] //Agenda desligada: 403
    [Route("api/v1/recursos")]
    [ApiController]
    public class RecursosController(IRecursoService recursoService) : ControllerBase
    {
        [Authorize(Policy = Politicas.PodeEditarRecursos)] //Atendente só consulta: 403
        [HttpPost]
        public async Task<IActionResult> PostAsync(RecursoRequest request)
        {
            try
            {
                var response = await recursoService.CriarRecurso(request);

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

        [Authorize(Policy = Politicas.PodeEditarRecursos)] //Atendente só consulta: 403
        [HttpPut("{id}")]
        public async Task<IActionResult> PutAsync(Guid id, RecursoRequest request)
        {
            try
            {
                var response = await recursoService.AtualizarRecurso(id, request);

                return Ok(response); //HTTP OK (200)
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

        [Authorize(Policy = Politicas.PodeEditarRecursos)] //Atendente só consulta: 403
        [HttpPatch("desativar/{id}")]
        public async Task<IActionResult> DesativarAsync(Guid id)
        {
            return await AlterarSituacaoAsync(id, ativo: false);
        }

        [Authorize(Policy = Politicas.PodeEditarRecursos)] //Atendente só consulta: 403
        [HttpPatch("ativar/{id}")]
        public async Task<IActionResult> AtivarAsync(Guid id)
        {
            return await AlterarSituacaoAsync(id, ativo: true);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync()
        {
            var response = await recursoService.ObterTodosRecursos();

            return Ok(response); //HTTP OK (200)
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(Guid id)
        {
            try
            {
                var response = await recursoService.ObterRecursoPorId(id);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        private async Task<IActionResult> AlterarSituacaoAsync(Guid id, bool ativo)
        {
            try
            {
                var response = await recursoService.AlterarSituacaoRecurso(id, ativo);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
