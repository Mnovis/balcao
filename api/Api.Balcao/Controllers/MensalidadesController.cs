using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Autorizacao;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Filters;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Balcao.Controllers
{
    [Authorize] //Só com token: sem ele a resposta é 401
    [ModuloAtivo(Modulo.Financeiro)] //Financeiro desligado: 403
    [Route("api/v1/mensalidades")]
    [ApiController]
    public class MensalidadesController(IMensalidadeService mensalidadeService) : ControllerBase
    {
        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpPost]
        public async Task<IActionResult> PostAsync(MensalidadeRequest request)
        {
            return await GravarAsync(() => mensalidadeService.CriarMensalidade(request), criado: true);
        }

        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpPut("{id}")]
        public async Task<IActionResult> PutAsync(Guid id, MensalidadeRequest request)
        {
            return await GravarAsync(() => mensalidadeService.AtualizarMensalidade(id, request), criado: false);
        }

        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpPatch("desativar/{id}")]
        public async Task<IActionResult> DesativarAsync(Guid id)
        {
            return await GravarAsync(() => mensalidadeService.AlterarSituacaoMensalidade(id, false), criado: false);
        }

        [Authorize(Policy = Politicas.PodeEditarFinanceiro)] //Atendente só consulta: 403
        [HttpPatch("ativar/{id}")]
        public async Task<IActionResult> AtivarAsync(Guid id)
        {
            return await GravarAsync(() => mensalidadeService.AlterarSituacaoMensalidade(id, true), criado: false);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllAsync()
        {
            return Ok(await mensalidadeService.ObterTodasMensalidades()); //HTTP OK (200)
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetByIdAsync(Guid id)
        {
            return await GravarAsync(() => mensalidadeService.ObterMensalidadePorId(id), criado: false);
        }

        private async Task<IActionResult> GravarAsync(Func<Task<MensalidadeResponse>> acao, bool criado)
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
            catch (ApplicationException e)
            {
                return StatusCode(404, new { mensagem = e.Message }); //HTTP NOT FOUND (404)
            }
        }
    }
}
