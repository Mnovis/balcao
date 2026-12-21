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
    [Authorize] //Só com token: sem ele a resposta é 401. Os três papéis marcam horários.
    [ModuloAtivo(Modulo.Agenda)] //Agenda desligada: 403 em todos os métodos
    [Route("api/v1/agendamentos")]
    [ApiController]
    public class AgendamentosController(IAgendamentoService agendamentoService) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> PostAsync(AgendamentoRequest request)
        {
            return await GravarAsync(() => agendamentoService.MarcarAgendamento(request), criado: true);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutAsync(Guid id, AgendamentoRequest request)
        {
            return await GravarAsync(() => agendamentoService.RemarcarAgendamento(id, request), criado: false);
        }

        [HttpPatch("concluir/{id}")]
        public async Task<IActionResult> ConcluirAsync(Guid id)
        {
            return await GravarAsync(() => agendamentoService.ConcluirAgendamento(id), criado: false);
        }

        [HttpPatch("cancelar/{id}")]
        public async Task<IActionResult> CancelarAsync(Guid id)
        {
            return await GravarAsync(() => agendamentoService.CancelarAgendamento(id), criado: false);
        }

        //Período obrigatório, com fuso: ?de=2026-12-21T03:00:00Z&ate=2026-12-28T03:00:00Z&recursoId=...
        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] DateTimeOffset de, [FromQuery] DateTimeOffset ate, [FromQuery] Guid? recursoId)
        {
            try
            {
                var response = await agendamentoService.ObterAgendamentosDoPeriodo(de, ate, recursoId);

                return Ok(response); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(Guid id)
        {
            try
            {
                var response = await agendamentoService.ObterAgendamentoPorId(id);

                return Ok(response); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        private async Task<IActionResult> GravarAsync(Func<Task<AgendamentoResponse>> acao, bool criado)
        {
            try
            {
                var response = await acao();

                return criado ? StatusCode(201, response) : Ok(response); //HTTP CREATED (201) ou OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
            catch (ConflitoException e)
            {
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409): horário ocupado ou status final
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
