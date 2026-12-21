using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Domain.Exceptions;
using Api.Balcao.Filters;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize] //Só com token: sem ele a resposta é 401
    [ModuloAtivo(Modulo.Financeiro)] //Financeiro desligado: 403 em todos os métodos
    [Route("api/v1/lancamentos")]
    [ApiController]
    public class LancamentosController(ILancamentoService lancamentoService) : ControllerBase
    {
        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpPost]
        public async Task<IActionResult> PostAsync(LancamentoRequest request)
        {
            return await GravarAsync(() => lancamentoService.CriarLancamento(request), criado: true);
        }

        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpPut("{id}")]
        public async Task<IActionResult> PutAsync(Guid id, LancamentoRequest request)
        {
            return await GravarAsync(() => lancamentoService.AtualizarLancamento(id, request), criado: false);
        }

        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAsync(Guid id)
        {
            return await GravarAsync(() => lancamentoService.ExcluirLancamento(id), criado: false);
        }

        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpPatch("pagar/{id}")]
        public async Task<IActionResult> PagarAsync(Guid id)
        {
            return await GravarAsync(() => lancamentoService.PagarLancamento(id), criado: false);
        }

        //Filtros opcionais: ?mes=2026-12&tipo=Receita&situacao=Vencido (sem mês, vale o mês atual)
        [HttpGet]
        public async Task<IActionResult> GetAllAsync([FromQuery] string? mes, [FromQuery] string? tipo, [FromQuery] string? situacao)
        {
            try
            {
                return Ok(await lancamentoService.ObterLancamentosDoMes(mes, tipo, situacao)); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
        }

        [HttpGet("resumo")]
        public async Task<IActionResult> GetResumoAsync([FromQuery] string? mes)
        {
            try
            {
                return Ok(await lancamentoService.ObterResumoDoMes(mes)); //HTTP OK (200)
            }
            catch (ValidationException e)
            {
                return StatusCode(400, e.Errors.Select(e => e.ErrorMessage)); //HTTP BAD REQUEST (400)
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetByIdAsync(Guid id)
        {
            try
            {
                return Ok(await lancamentoService.ObterLancamentoPorId(id)); //HTTP OK (200)
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }

        private async Task<IActionResult> GravarAsync(Func<Task<LancamentoResponse>> acao, bool criado)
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
                return StatusCode(409, new { mensagem = e.Message }); //HTTP CONFLICT (409): lançamento já pago
            }
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
